using Application.Domain;

namespace Application.Abstractions;

/// <summary>Resolves the <see cref="IOperationHandler"/> for a given operation type.</summary>
public interface IOperationHandlerDispatcher
{
    /// <summary>Returns the handler for <paramref name="type"/>, or throws if unsupported.</summary>
    IOperationHandler Resolve(OperationType type);

    /// <summary>True if a handler is registered for <paramref name="type"/>.</summary>
    bool IsSupported(OperationType type);
}
