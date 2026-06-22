namespace Application.Domain;

/// <summary>Raised when a request specifies an operation type with no registered handler.</summary>
public sealed class UnsupportedOperationTypeException(OperationType type)
    : Exception($"Operation type '{type}' is not supported.")
{
    public OperationType Type { get; } = type;
}
