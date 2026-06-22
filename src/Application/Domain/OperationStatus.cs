namespace Application.Domain;

/// <summary>Operation lifecycle states: Pending → Processing → terminal.</summary>
public enum OperationStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    TimedOut = 4,
    Cancelled = 5
}
