using Application.Abstractions;
using Application.Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="IOperationRepository"/>.</summary>
public sealed class OperationRepository(OperationDbContext context) : IOperationRepository
{
    public async Task AddAsync(Operation operation, CancellationToken cancellationToken)
    {
        await context.Operations.AddAsync(operation, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<Operation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Operations.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task UpdateAsync(Operation operation, CancellationToken cancellationToken)
    {
        context.Operations.Update(operation);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Operation>> QueryAsync(
        OperationStatus? status,
        OperationType? type,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        IQueryable<Operation> query = context.Operations.AsNoTracking();

        if (status is not null)
        {
            query = query.Where(o => o.Status == status);
        }

        if (type is not null)
        {
            query = query.Where(o => o.Type == type);
        }

        return await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
