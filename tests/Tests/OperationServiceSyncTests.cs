using Application.Abstractions;
using Application.Domain;
using Application.Handlers;
using Application.Options;
using Application.Services;
using Infrastructure.Persistence;
using Infrastructure.Processing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Application.Tests;

public sealed class OperationServiceSyncTests
{
    private static OperationDbContext NewContext() =>
        new(new DbContextOptionsBuilder<OperationDbContext>()
            .UseInMemoryDatabase($"sync-{Guid.NewGuid()}")
            .Options);

    private static (OperationService service, OperationRepository repo) BuildService(
        SimulatedHandlerOptions handlerOptions,
        TimeSpan timeout,
        OperationDbContext ctx,
        bool registerAllHandlers = true)
    {
        var opt = Microsoft.Extensions.Options.Options.Create(handlerOptions);
        IEnumerable<IOperationHandler> handlers = registerAllHandlers
            ?
            [
                new DataSyncHandler(opt),
                new FileImportHandler(opt),
                new ReportGenerationHandler(opt),
                new WebhookDispatchHandler(opt),
                new ExternalDataHandler(opt)
            ]
            : [new DataSyncHandler(opt)];

        var dispatcher = new OperationHandlerDispatcher(handlers);
        var processor = new OperationProcessor(
            dispatcher,
            Microsoft.Extensions.Options.Options.Create(new TimeoutOptions { OperationTimeout = timeout }),
            Microsoft.Extensions.Options.Options.Create(new RetryOptions { MaxRetries = 0 }));
        var repo = new OperationRepository(ctx);
        var service = new OperationService(
            repo, processor, dispatcher, new NoopQueue(), new OperationCancellationRegistry());
        return (service, repo);
    }

    private sealed class NoopQueue : IOperationQueue
    {
        public ValueTask EnqueueAsync(Guid id, CancellationToken ct) => ValueTask.CompletedTask;
        public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken ct) =>
            AsyncEnumerable();
        private static async IAsyncEnumerable<Guid> AsyncEnumerable()
        {
            await Task.CompletedTask;
            yield break;
        }
    }

    [Fact]
    public async Task Sync_Completes_Within_Budget()
    {
        await using var ctx = NewContext();
        var opts = new SimulatedHandlerOptions { Default = new HandlerBehavior { Delay = TimeSpan.Zero } };
        var (service, repo) = BuildService(opts, TimeSpan.FromSeconds(5), ctx);

        var op = await service.ExecuteSyncAsync(OperationType.DataSync, "{}", CancellationToken.None);

        Assert.Equal(OperationStatus.Completed, op.Status);
        Assert.False(string.IsNullOrWhiteSpace(op.Result));
        var persisted = await repo.GetByIdAsync(op.Id, CancellationToken.None);
        Assert.Equal(OperationStatus.Completed, persisted!.Status);
    }

    [Fact]
    public async Task Sync_Exceeds_Budget_TimesOut()
    {
        await using var ctx = NewContext();
        var opts = new SimulatedHandlerOptions
        {
            Default = new HandlerBehavior { Delay = TimeSpan.FromSeconds(30) }
        };
        var (service, repo) = BuildService(opts, TimeSpan.FromMilliseconds(50), ctx);

        var op = await service.ExecuteSyncAsync(OperationType.DataSync, null, CancellationToken.None);

        Assert.Equal(OperationStatus.TimedOut, op.Status);
        Assert.True(op.IsTimedOut);
        var persisted = await repo.GetByIdAsync(op.Id, CancellationToken.None);
        Assert.Equal(OperationStatus.TimedOut, persisted!.Status);
    }

    [Fact]
    public async Task Sync_Failing_Handler_Ends_Failed()
    {
        await using var ctx = NewContext();
        var opts = new SimulatedHandlerOptions
        {
            Default = new HandlerBehavior { Delay = TimeSpan.Zero, AlwaysFail = true }
        };
        var (service, repo) = BuildService(opts, TimeSpan.FromSeconds(5), ctx);

        var op = await service.ExecuteSyncAsync(OperationType.DataSync, null, CancellationToken.None);

        Assert.Equal(OperationStatus.Failed, op.Status);
        Assert.False(string.IsNullOrWhiteSpace(op.ErrorMessage));
    }

    [Fact]
    public async Task Sync_Unsupported_Type_Throws()
    {
        await using var ctx = NewContext();
        var opts = new SimulatedHandlerOptions();
        var (service, repo) = BuildService(opts, TimeSpan.FromSeconds(5), ctx, registerAllHandlers: false);

        await Assert.ThrowsAsync<UnsupportedOperationTypeException>(
            () => service.ExecuteSyncAsync(OperationType.FileImport, null, CancellationToken.None));

        var all = await repo.QueryAsync(null, null, 0, 100, CancellationToken.None);
        Assert.Empty(all);
    }
}
