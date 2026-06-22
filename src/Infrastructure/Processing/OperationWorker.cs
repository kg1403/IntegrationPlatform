using System.Collections.Concurrent;
using Application.Abstractions;
using Application.Domain;
using Application.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Processing;

/// <summary>
/// Single <see cref="BackgroundService"/> consuming the operation channel and dispatching
/// work to a <see cref="SemaphoreSlim"/>-bounded pool of concurrent loops. Each
/// operation runs in its own DI scope so the EF Core <c>DbContext</c> stays thread-safe.
/// </summary>
public sealed class OperationWorker(
    IOperationQueue queue,
    IServiceScopeFactory scopeFactory,
    IOperationCancellationRegistry cancellationRegistry,
    IOptions<ProcessingOptions> options,
    ILogger<OperationWorker> logger) : BackgroundService
{
    private readonly SemaphoreSlim _gate =
        new(options.Value.MaxDegreeOfParallelism, options.Value.MaxDegreeOfParallelism);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var inFlight = new ConcurrentDictionary<Guid, Task>();

        try
        {
            await foreach (var id in queue.DequeueAllAsync(stoppingToken))
            {
                await _gate.WaitAsync(stoppingToken);

                var key = Guid.NewGuid();
                var task = RunGuardedAsync(id, stoppingToken);
                inFlight[key] = task.ContinueWith(
                    _ => inFlight.TryRemove(key, out _),
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }
        }
        catch (OperationCanceledException)
        {
        }

        await Task.WhenAll(inFlight.Values);
    }

    private async Task RunGuardedAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await ProcessOneAsync(id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error processing operation {OperationId}", id);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ProcessOneAsync(Guid id, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IOperationRepository>();
        var processor = scope.ServiceProvider.GetRequiredService<IOperationProcessor>();

        var operation = await repository.GetByIdAsync(id, cancellationToken);
        if (operation is null || operation.Status != OperationStatus.Pending)
        {
            return;
        }

        operation.Start();
        await repository.UpdateAsync(operation, cancellationToken);

        var operationToken = cancellationRegistry.Register(id, cancellationToken);
        try
        {
            await processor.ProcessAsync(operation, operationToken);
            await repository.UpdateAsync(operation, cancellationToken);
        }
        finally
        {
            cancellationRegistry.Remove(id);
        }
    }
}
