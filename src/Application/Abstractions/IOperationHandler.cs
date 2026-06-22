using Application.Domain;

namespace Application.Abstractions;

/// <summary>A per-type integration operation handler.</summary>
public interface IOperationHandler
{
    /// <summary>The operation type this handler services.</summary>
    OperationType Type { get; }

    /// <summary>Executes the operation, returning a serialized result payload.</summary>
    Task<string> HandleAsync(Operation operation, CancellationToken cancellationToken);
}
