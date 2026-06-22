using System.Collections.Concurrent;
using Application.Abstractions;

namespace Infrastructure.Processing;

/// <summary><see cref="ConcurrentDictionary{TKey,TValue}"/>-backed cancellation registry.</summary>
public sealed class OperationCancellationRegistry : IOperationCancellationRegistry
{
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _registry = new();

    public CancellationToken Register(Guid operationId, CancellationToken linkedToken)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(linkedToken);
        _registry[operationId] = cts;
        return cts.Token;
    }

    public bool Cancel(Guid operationId)
    {
        if (_registry.TryGetValue(operationId, out var cts))
        {
            cts.Cancel();
            return true;
        }

        return false;
    }

    public void Remove(Guid operationId)
    {
        if (_registry.TryRemove(operationId, out var cts))
        {
            cts.Dispose();
        }
    }
}
