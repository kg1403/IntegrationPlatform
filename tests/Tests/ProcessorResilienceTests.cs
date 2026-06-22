using Application.Abstractions;
using Application.Domain;
using Application.Handlers;
using Application.Options;
using Application.Services;

namespace Application.Tests;

public sealed class ProcessorResilienceTests
{
    private static OperationProcessor BuildProcessor(
        IOperationHandler handler, RetryOptions retry, TimeoutOptions timeout)
    {
        var dispatcher = new OperationHandlerDispatcher([handler]);
        return new OperationProcessor(
            dispatcher,
            Microsoft.Extensions.Options.Options.Create(timeout),
            Microsoft.Extensions.Options.Options.Create(retry));
    }

    private static IOperationHandler Handler(OperationType type, HandlerBehavior behavior)
    {
        var opts = new SimulatedHandlerOptions();
        opts.Behaviors[type] = behavior;
        var o = Microsoft.Extensions.Options.Options.Create(opts);
        return type switch
        {
            OperationType.DataSync => new DataSyncHandler(o),
            OperationType.FileImport => new FileImportHandler(o),
            OperationType.ReportGeneration => new ReportGenerationHandler(o),
            OperationType.WebhookDispatch => new WebhookDispatchHandler(o),
            _ => new ExternalDataHandler(o)
        };
    }

    [Fact]
    public async Task Transient_Failure_Is_Retried_Then_Completed()
    {
        var handler = Handler(OperationType.FileImport,
            new HandlerBehavior { Delay = TimeSpan.Zero, FailFirstAttempts = 1 });
        var processor = BuildProcessor(handler,
            new RetryOptions { MaxRetries = 3, BaseDelay = TimeSpan.Zero },
            new TimeoutOptions { OperationTimeout = TimeSpan.FromSeconds(5) });
        var op = Operation.Create(OperationType.FileImport);

        await processor.ProcessAsync(op, CancellationToken.None);

        Assert.Equal(OperationStatus.Completed, op.Status);
        Assert.Equal(2, op.AttemptCount);
        Assert.False(string.IsNullOrWhiteSpace(op.Result));
    }

    [Fact]
    public async Task Permanent_Failure_Ends_Failed_After_Retries()
    {
        var handler = Handler(OperationType.DataSync,
            new HandlerBehavior { Delay = TimeSpan.Zero, AlwaysFail = true });
        var processor = BuildProcessor(handler,
            new RetryOptions { MaxRetries = 2, BaseDelay = TimeSpan.Zero },
            new TimeoutOptions { OperationTimeout = TimeSpan.FromSeconds(5) });
        var op = Operation.Create(OperationType.DataSync);

        await processor.ProcessAsync(op, CancellationToken.None);

        Assert.Equal(OperationStatus.Failed, op.Status);
        Assert.False(string.IsNullOrWhiteSpace(op.ErrorMessage));
        Assert.Equal(3, op.AttemptCount);
    }

    [Fact]
    public async Task Slow_Handler_Ends_TimedOut()
    {
        var handler = Handler(OperationType.ExternalData,
            new HandlerBehavior { Delay = TimeSpan.FromSeconds(30) });
        var processor = BuildProcessor(handler,
            new RetryOptions { MaxRetries = 0, BaseDelay = TimeSpan.Zero },
            new TimeoutOptions { OperationTimeout = TimeSpan.FromMilliseconds(50) });
        var op = Operation.Create(OperationType.ExternalData);

        await processor.ProcessAsync(op, CancellationToken.None);

        Assert.Equal(OperationStatus.TimedOut, op.Status);
        Assert.True(op.IsTimedOut);
        Assert.False(string.IsNullOrWhiteSpace(op.ErrorMessage));
    }
}
