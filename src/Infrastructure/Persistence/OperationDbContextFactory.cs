using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Persistence;

/// <summary>
/// Design-time factory so <c>dotnet ef migrations</c> can build the context
/// without the API host. Uses the default SQLite file.
/// </summary>
public sealed class OperationDbContextFactory : IDesignTimeDbContextFactory<OperationDbContext>
{
    public OperationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<OperationDbContext>()
            .UseSqlite("Data Source=operations.db")
            .Options;
        return new OperationDbContext(options);
    }
}
