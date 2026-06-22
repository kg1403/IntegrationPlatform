using Application.Domain;

namespace Application.Abstractions;

/// <summary>
/// Executes an operation with timeout and retry policies, managing its state transitions 
/// (Pending → Processing → terminal). Mutates the entity in place; caller handles persistence.
/// </summary>
public interface IOperationProcessor
{
    Task ProcessAsync(Operation operation, CancellationToken cancellationToken);
}
