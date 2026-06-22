using Application.Abstractions;
using Application.Domain;

namespace Application.Services;

/// <summary>
/// Orchestrates both the synchronous (inline) and asynchronous (register + queue) paths
/// for operations. The single seam controllers delegate to.
/// </summary>
public sealed class OperationService(
    IOperationRepository repository,
    IOperationProcessor processor,
    IOperationHandlerDispatcher dispatcher,
    IOperationQueue queue,
    IOperationCancellationRegistry cancellationRegistry)
{
    /// <summary>Runs an operation inline under a per-request timeout and returns its terminal state.</summary>
    public async Task<Operation> ExecuteSyncAsync(
        OperationType type, string? payload, CancellationToken cancellationToken)
    {
        EnsureSupported(type);

        var operation = Operation.Create(type, payload);
        await repository.AddAsync(operation, cancellationToken);
        await processor.ProcessAsync(operation, cancellationToken);
        await repository.UpdateAsync(operation, cancellationToken);
        return operation;
    }

    /// <summary>Registers an operation for background execution: persist Pending, enqueue its id.</summary>
    public async Task<Operation> RegisterAsync(
        OperationType type, string? payload, CancellationToken cancellationToken)
    {
        EnsureSupported(type);

        var operation = Operation.Create(type, payload);
        await repository.AddAsync(operation, cancellationToken);
        await queue.EnqueueAsync(operation.Id, cancellationToken);
        return operation;
    }

    /// <summary>
    /// Cancels a pending or in-flight operation. Pending operations are marked
    /// Cancelled directly (the worker skips them on dequeue); in-flight operations are signalled
    /// via the cancellation registry so the worker transitions them to Cancelled.
    /// </summary>
    public async Task<CancelOutcome> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var operation = await repository.GetByIdAsync(id, cancellationToken);
        if (operation is null)
        {
            return CancelOutcome.NotFound;
        }

        switch (operation.Status)
        {
            case OperationStatus.Pending:
                operation.Cancel();
                await repository.UpdateAsync(operation, cancellationToken);
                cancellationRegistry.Cancel(id); // cover the race where the worker just started
                return CancelOutcome.Cancelled;

            case OperationStatus.Processing:
                cancellationRegistry.Cancel(id);
                return CancelOutcome.Cancelled;

            default:
                return CancelOutcome.AlreadyTerminal;
        }
    }

    /// <summary>Returns an operation by id, or null if unknown.</summary>
    public Task<Operation?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(id, cancellationToken);

    /// <summary>Returns operation history with optional filters and paging.</summary>
    public Task<IReadOnlyList<Operation>> GetHistoryAsync(
        OperationStatus? status, OperationType? type, int skip, int take,
        CancellationToken cancellationToken) =>
        repository.QueryAsync(status, type, skip, take, cancellationToken);

    private void EnsureSupported(OperationType type)
    {
        if (!dispatcher.IsSupported(type))
        {
            throw new UnsupportedOperationTypeException(type);
        }
    }
}
