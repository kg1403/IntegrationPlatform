using Application.Abstractions;
using Application.Domain;
using Application.Handlers;
using Application.Options;
using Application.Services;
using Infrastructure.Persistence;
using Infrastructure.Processing;
using Microsoft.EntityFrameworkCore;

namespace Application.Tests;

public sealed class QueueAndRegisterTests
{
    private static OperationDbContext NewContext() =>
        new(new DbContextOptionsBuilder<OperationDbContext>()
            .UseInMemoryDatabase($"reg-{Guid.NewGuid()}")
            .Options);

    [Fact]
    public async Task Channel_Enqueue_Then_Dequeue_RoundTrips()
    {
        IOperationQueue queue = new ChannelOperationQueue();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        await queue.EnqueueAsync(a, CancellationToken.None);
        await queue.EnqueueAsync(b, CancellationToken.None);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var read = new List<Guid>();
        await foreach (var id in queue.DequeueAllAsync(cts.Token))
        {
            read.Add(id);
            if (read.Count == 2)
            {
                break;
            }
        }

        Assert.Equal([a, b], read);
    }

    [Fact]
    public async Task Register_Persists_Pending_And_Enqueues()
    {
        await using var ctx = NewContext();
        var opt = Microsoft.Extensions.Options.Options.Create(
            new SimulatedHandlerOptions { Default = new HandlerBehavior { Delay = TimeSpan.Zero } });
        IEnumerable<IOperationHandler> handlers = [new DataSyncHandler(opt)];
        var dispatcher = new OperationHandlerDispatcher(handlers);
        var processor = new OperationProcessor(
            dispatcher,
            Microsoft.Extensions.Options.Options.Create(new TimeoutOptions()),
            Microsoft.Extensions.Options.Options.Create(new RetryOptions()));
        var repo = new OperationRepository(ctx);
        var queue = new ChannelOperationQueue();
        var service = new OperationService(
            repo, processor, dispatcher, queue, new OperationCancellationRegistry());

        var op = await service.RegisterAsync(OperationType.DataSync, "{}", CancellationToken.None);

        Assert.NotEqual(Guid.Empty, op.Id);
        Assert.Equal(OperationStatus.Pending, op.Status);

        var persisted = await repo.GetByIdAsync(op.Id, CancellationToken.None);
        Assert.Equal(OperationStatus.Pending, persisted!.Status);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        Guid dequeued = default;
        await foreach (var id in queue.DequeueAllAsync(cts.Token))
        {
            dequeued = id;
            break;
        }
        Assert.Equal(op.Id, dequeued);
    }

    [Fact]
    public async Task Register_Unsupported_Type_Throws()
    {
        await using var ctx = NewContext();
        var opt = Microsoft.Extensions.Options.Options.Create(new SimulatedHandlerOptions());
        var dispatcher = new OperationHandlerDispatcher([new DataSyncHandler(opt)]);
        var processor = new OperationProcessor(
            dispatcher,
            Microsoft.Extensions.Options.Options.Create(new TimeoutOptions()),
            Microsoft.Extensions.Options.Options.Create(new RetryOptions()));
        var service = new OperationService(
            new OperationRepository(ctx), processor, dispatcher,
            new ChannelOperationQueue(), new OperationCancellationRegistry());

        await Assert.ThrowsAsync<UnsupportedOperationTypeException>(
            () => service.RegisterAsync(OperationType.WebhookDispatch, null, CancellationToken.None));
    }
}
