using Application.Options;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Tests.Api;

/// <summary>
/// Hosts the real API (<see cref="Program"/>) but swaps the SQLite store for the EF Core
/// InMemory provider and uses fast simulated handlers so endpoint tests are deterministic.
/// </summary>
public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"api-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<OperationDbContext>));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<OperationDbContext>(o => o.UseInMemoryDatabase(_dbName));

            services.Configure<SimulatedHandlerOptions>(o =>
                o.Default = new HandlerBehavior { Delay = TimeSpan.Zero });
        });
    }
}
