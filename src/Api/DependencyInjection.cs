using Application.Abstractions;
using Application.Handlers;
using Application.Options;
using Application.Services;
using Infrastructure.Persistence;
using Infrastructure.Processing;
using Microsoft.EntityFrameworkCore;

namespace Api;

/// <summary>Composition root wiring the layered solution (ADR-8).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddIntegrationPlatform(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SimulatedHandlerOptions>(
            configuration.GetSection(SimulatedHandlerOptions.SectionName));
        services.Configure<RetryOptions>(configuration.GetSection(RetryOptions.SectionName));
        services.Configure<TimeoutOptions>(configuration.GetSection(TimeoutOptions.SectionName));
        services.Configure<ProcessingOptions>(configuration.GetSection(ProcessingOptions.SectionName));

        var connectionString =
            configuration.GetConnectionString("Operations") ?? "Data Source=operations.db";
        services.AddDbContext<OperationDbContext>(o => o.UseSqlite(connectionString));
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
        services.AddHostedService<OperationWorker>();

        services.AddScoped<OperationService>();

        return services;
    }
}
