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

public sealed class OperationWorkerTests
{
    private static ServiceProvider BuildProvider(SimulatedHandlerOptions handlerOptions, int dop = 4)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var dbName = $"worker-{Guid.NewGuid()}";
        services.AddDbContext<OperationDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IOperationRepository, OperationRepository>();
        services.AddScoped<IOperationProcessor, OperationProcessor>();
        services.AddSingleton<IOperationHandlerDispatcher, OperationHandlerDispatcher>();
        services.AddSingleton<IOperationHandler, DataSyncHandler>();
        services.AddSingleton<IOperationHandler, FileImportHandler>();
        services.AddSingleton<IOperationHandler, ReportGenerationHandler>();
        services.AddSingleton<IOperationHandler, WebhookDispatchHandler>();
        services.AddSingleton<IOperationHandler, ExternalDataHandler>();
        services.AddSingleton<IOperationQueue, ChannelOperationQueue>();
        services.AddSingleton<IOperationCancellationRegistry, OperationCancellationRegistry>();
        services.AddScoped<OperationService>();
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(handlerOptions));
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new TimeoutOptions()));
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new RetryOptions { MaxRetries = 0 }));
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(
            new ProcessingOptions { MaxDegreeOfParallelism = dop }));
        services.AddHostedService<OperationWorker>();
        return services.BuildServiceProvider();
    }

    private static async Task<OperationStatus> WaitForStatusAsync(
        IServiceProvider provider, Guid id, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            using var scope = provider.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IOperationRepository>();
            var op = await repo.GetByIdAsync(id, CancellationToken.None);
            if (op is not null && op.Status is not (OperationStatus.Pending or OperationStatus.Processing))
            {
                return op.Status;
            }
            await Task.Delay(25);
        }
        return OperationStatus.Pending;
    }

    [Fact]
    public async Task Worker_Processes_Queued_Operation()
    {
        var opts = new SimulatedHandlerOptions { Default = new HandlerBehavior { Delay = TimeSpan.Zero } };
        await using var provider = BuildProvider(opts);
        var worker = provider.GetServices<IHostedService>().OfType<OperationWorker>().Single();
        await worker.StartAsync(CancellationToken.None);

        Guid id;
        using (var scope = provider.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<OperationService>();
            var op = await service.RegisterAsync(OperationType.DataSync, "{}", CancellationToken.None);
            id = op.Id;
            Assert.Equal(OperationStatus.Pending, op.Status);
        }

        var status = await WaitForStatusAsync(provider, id, TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(OperationStatus.Completed, status);
    }

    [Fact]
    public async Task Worker_Processes_Many_Concurrently()
    {
        var opts = new SimulatedHandlerOptions
        {
            Default = new HandlerBehavior { Delay = TimeSpan.FromMilliseconds(20) }
        };
        await using var provider = BuildProvider(opts, dop: 4);
        var worker = provider.GetServices<IHostedService>().OfType<OperationWorker>().Single();
        await worker.StartAsync(CancellationToken.None);

        var ids = new List<Guid>();
        var types = Enum.GetValues<OperationType>();
        using (var scope = provider.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<OperationService>();
            for (var i = 0; i < 30; i++)
            {
                var op = await service.RegisterAsync(types[i % types.Length], null, CancellationToken.None);
                ids.Add(op.Id);
            }
        }

        var statuses = await Task.WhenAll(
            ids.Select(id => WaitForStatusAsync(provider, id, TimeSpan.FromSeconds(10))));
        await worker.StopAsync(CancellationToken.None);

        Assert.All(statuses, s => Assert.Equal(OperationStatus.Completed, s));
        Assert.Equal(30, statuses.Length);
    }
}
