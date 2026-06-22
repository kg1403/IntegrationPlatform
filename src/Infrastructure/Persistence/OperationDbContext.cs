using Application.Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>EF Core context owning the <see cref="Operation"/> table.</summary>
public sealed class OperationDbContext(DbContextOptions<OperationDbContext> options)
    : DbContext(options)
{
    public DbSet<Operation> Operations => Set<Operation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Operation>();
        entity.HasKey(o => o.Id);
        entity.Property(o => o.Type).HasConversion<int>();
        entity.Property(o => o.Status).HasConversion<int>();
        entity.Property(o => o.Result);
        entity.Property(o => o.Payload);
        entity.Property(o => o.ErrorMessage);

        entity.Property(o => o.CreatedAt)
        .HasConversion(
            v => v.Ticks,
            v => new DateTimeOffset(v, TimeSpan.Zero)
        );

        entity.HasIndex(o => new { o.Status, o.Type, o.CreatedAt });
    }
}
