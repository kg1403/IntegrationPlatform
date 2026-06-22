namespace Application.Abstractions;

/// <summary>In-process queue feeding registered operation ids to the worker.</summary>
public interface IOperationQueue
{
    ValueTask EnqueueAsync(Guid operationId, CancellationToken cancellationToken);

    /// <summary>Streams queued operation ids until the queue is completed/cancelled.</summary>
    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken);
}
