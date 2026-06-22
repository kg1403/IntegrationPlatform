using Application.Abstractions;
using Application.Domain;
using Application.Options;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using Polly.Timeout;

namespace Application.Services;

/// <summary>
/// Default <see cref="IOperationProcessor"/>: resolves the handler, starts the
/// operation and runs it through a Polly resilience pipeline composing a retry-with-backoff
/// strategy around a per-attempt timeout. A <see cref="TimeoutRejectedException"/> maps to
/// TimedOut; exhausted retries map to Failed. Mutates the operation to a terminal state.
/// </summary>
public sealed class OperationProcessor : IOperationProcessor
{
    private readonly IOperationHandlerDispatcher _dispatcher;
    private readonly TimeoutOptions _timeout;
    private readonly ResiliencePipeline _pipeline;

    public OperationProcessor(
        IOperationHandlerDispatcher dispatcher,
        IOptions<TimeoutOptions> timeoutOptions,
        IOptions<RetryOptions> retryOptions)
    {
        _dispatcher = dispatcher;
        _timeout = timeoutOptions.Value;
        var retry = retryOptions.Value;

        var builder = new ResiliencePipelineBuilder();

        if (retry.MaxRetries > 0)
        {
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = retry.MaxRetries,
                Delay = retry.BaseDelay,
                BackoffType = DelayBackoffType.Constant,
                ShouldHandle = new PredicateBuilder().Handle<Exception>(ex =>
                    ex is not OperationCanceledException and not TimeoutRejectedException)
            });
        }

        builder.AddTimeout(new TimeoutStrategyOptions { Timeout = _timeout.OperationTimeout });
        _pipeline = builder.Build();
    }

    public async Task ProcessAsync(Operation operation, CancellationToken cancellationToken)
    {
        var handler = _dispatcher.Resolve(operation.Type);

        // The worker may have already started (and persisted) the Processing state; only
        // transition here when the caller (e.g. the sync path) handed us a Pending operation.
        if (operation.Status == OperationStatus.Pending)
        {
            operation.Start();
        }

        try
        {
            var result = await _pipeline.ExecuteAsync(
                async token =>
                {
                    operation.RecordAttempt();
                    return await handler.HandleAsync(operation, token);
                },
                cancellationToken);

            operation.Complete(result);
        }
        catch (TimeoutRejectedException)
        {
            operation.TimeOut($"Operation exceeded the {_timeout.OperationTimeout} budget.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            operation.Cancel();
        }
        catch (Exception ex)
        {
            operation.Fail(ex.Message);
        }
    }
}
