using Application.Domain;

namespace Application.Abstractions;

/// <summary>Persistence seam for <see cref="Operation"/> aggregates.</summary>
public interface IOperationRepository
{
    Task AddAsync(Operation operation, CancellationToken cancellationToken);

    Task<Operation?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task UpdateAsync(Operation operation, CancellationToken cancellationToken);

    /// <summary>History query with optional status/type filters and skip/take paging.</summary>
    Task<IReadOnlyList<Operation>> QueryAsync(
        OperationStatus? status,
        OperationType? type,
        int skip,
        int take,
        CancellationToken cancellationToken);
}
