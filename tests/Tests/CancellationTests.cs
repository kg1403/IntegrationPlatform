using Application.Abstractions;
using Application.Domain;
using Application.Handlers;
using Application.Options;
using Application.Services;
using Infrastructure.Persistence;
using Infrastructure.Processing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Application.Tests;

public sealed class CancellationTests
{
    private static ServiceProvider BuildProvider(SimulatedHandlerOptions handlerOptions)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var dbName = $"cancel-{Guid.NewGuid()}";
        services.AddDbContext<OperationDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IOperationRepository, OperationRepository>();
        services.AddScoped<IOperationProcessor, OperationProcessor>();
        services.AddSingleton<IOperationHandlerDispatcher, OperationHandlerDispatcher>();
        services.AddSingleton<IOperationHandler, DataSyncHandler>();
        services.AddSingleton<IOperationHandler, ExternalDataHandler>();
        services.AddSingleton<IOperationQueue, ChannelOperationQueue>();
        services.AddSingleton<IOperationCancellationRegistry, OperationCancellationRegistry>();
        services.AddScoped<OperationService>();
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(handlerOptions));
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new TimeoutOptions { OperationTimeout = TimeSpan.FromSeconds(30) }));
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new RetryOptions { MaxRetries = 0 }));
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new ProcessingOptions { MaxDegreeOfParallelism = 4 }));
        services.AddHostedService<OperationWorker>();
        return services.BuildServiceProvider();
    }

    private static async Task<Operation?> GetAsync(IServiceProvider provider, Guid id)
    {
        using var scope = provider.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IOperationRepository>();
        return await repo.GetByIdAsync(id, CancellationToken.None);
    }

    private static async Task<Operation?> WaitUntilAsync(
        IServiceProvider provider, Guid id, Func<Operation, bool> predicate, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            var op = await GetAsync(provider, id);
            if (op is not null && predicate(op))
            {
                return op;
            }
            await Task.Delay(25);
        }
        return await GetAsync(provider, id);
    }

    [Fact]
    public async Task Pending_Cancelled_Is_Never_Run()
    {
        var opts = new SimulatedHandlerOptions { Default = new HandlerBehavior { Delay = TimeSpan.Zero } };
        await using var provider = BuildProvider(opts);
        var worker = provider.GetServices<IHostedService>().OfType<OperationWorker>().Single();

        Guid id;
        using (var scope = provider.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<OperationService>();
            var op = await service.RegisterAsync(OperationType.DataSync, null, CancellationToken.None);
            id = op.Id;
            var outcome = await service.CancelAsync(id, CancellationToken.None);
            Assert.Equal(CancelOutcome.Cancelled, outcome);
        }

        await worker.StartAsync(CancellationToken.None);
        await Task.Delay(200);
        await worker.StopAsync(CancellationToken.None);

        var final = await GetAsync(provider, id);
        Assert.Equal(OperationStatus.Cancelled, final!.Status);
        Assert.Null(final.Result);
    }

    [Fact]
    public async Task InFlight_Cancellation_Ends_Cancelled()
    {
        var opts = new SimulatedHandlerOptions
        {
            Default = new HandlerBehavior { Delay = TimeSpan.FromSeconds(30) }
        };
        await using var provider = BuildProvider(opts);
        var worker = provider.GetServices<IHostedService>().OfType<OperationWorker>().Single();
        await worker.StartAsync(CancellationToken.None);

        Guid id;
        using (var scope = provider.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<OperationService>();
            var op = await service.RegisterAsync(OperationType.ExternalData, null, CancellationToken.None);
            id = op.Id;
        }

        var processing = await WaitUntilAsync(
            provider, id, o => o.Status == OperationStatus.Processing, TimeSpan.FromSeconds(5));
        Assert.Equal(OperationStatus.Processing, processing!.Status);

        using (var scope = provider.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<OperationService>();
            var outcome = await service.CancelAsync(id, CancellationToken.None);
            Assert.Equal(CancelOutcome.Cancelled, outcome);
        }

        var final = await WaitUntilAsync(
            provider, id, o => o.Status == OperationStatus.Cancelled, TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(OperationStatus.Cancelled, final!.Status);
    }

    [Fact]
    public async Task Cancel_Unknown_And_Terminal_Outcomes()
    {
        var opts = new SimulatedHandlerOptions { Default = new HandlerBehavior { Delay = TimeSpan.Zero } };
        await using var provider = BuildProvider(opts);

        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<OperationService>();

        Assert.Equal(CancelOutcome.NotFound,
            await service.CancelAsync(Guid.NewGuid(), CancellationToken.None));

        var done = await service.ExecuteSyncAsync(OperationType.DataSync, null, CancellationToken.None);
        Assert.Equal(OperationStatus.Completed, done.Status);
        Assert.Equal(CancelOutcome.AlreadyTerminal,
            await service.CancelAsync(done.Id, CancellationToken.None));
    }
}
