using Application.Abstractions;
using Application.Domain;

namespace Application.Handlers;

/// <summary>Maps an <see cref="OperationType"/> to its registered handler.</summary>
public sealed class OperationHandlerDispatcher : IOperationHandlerDispatcher
{
    private readonly IReadOnlyDictionary<OperationType, IOperationHandler> _handlers;

    public OperationHandlerDispatcher(IEnumerable<IOperationHandler> handlers) =>
        _handlers = handlers.ToDictionary(h => h.Type);

    public IOperationHandler Resolve(OperationType type) =>
        _handlers.TryGetValue(type, out var handler)
            ? handler
            : throw new NotSupportedException($"No handler registered for operation type {type}.");

    public bool IsSupported(OperationType type) => _handlers.ContainsKey(type);
}
