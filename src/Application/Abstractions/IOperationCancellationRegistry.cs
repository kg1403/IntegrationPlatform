namespace Application.Abstractions;

/// <summary>
/// Thread-safe registry of per-operation <see cref="CancellationTokenSource"/>s for in-flight
/// work. The worker registers a token when it starts an operation; the cancel endpoint
/// signals it. Single-instance only — horizontal scaling is out of scope.
/// </summary>
public interface IOperationCancellationRegistry
{
    /// <summary>Registers a CTS linked to <paramref name="linkedToken"/> and returns its token.</summary>
    CancellationToken Register(Guid operationId, CancellationToken linkedToken);

    /// <summary>Signals cancellation for an in-flight operation; returns false if not registered.</summary>
    bool Cancel(Guid operationId);

    /// <summary>Removes and disposes the registry entry once processing finishes.</summary>
    void Remove(Guid operationId);
}
