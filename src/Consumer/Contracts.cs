namespace Consumer;

/// <summary>Consumer-side mirror of the public operation type catalogue.</summary>
public enum OperationType
{
    DataSync,
    FileImport,
    ReportGeneration,
    WebhookDispatch,
    ExternalData
}

/// <summary>Consumer-side mirror of the operation status lifecycle.</summary>
public enum OperationStatus
{
    Pending,
    Processing,
    Completed,
    Failed,
    TimedOut,
    Cancelled
}

/// <summary>Consumer-side mirror of the full operation response.</summary>
public sealed record OperationDto(
    Guid Id,
    OperationType Type,
    OperationStatus Status,
    DateTimeOffset CreatedAt,
    double? ProcessingDurationMs,
    string? Result,
    string? ErrorMessage,
    bool IsTimedOut,
    int AttemptCount)
{
    public bool IsTerminal => Status is OperationStatus.Completed
        or OperationStatus.Failed or OperationStatus.TimedOut or OperationStatus.Cancelled;
}

/// <summary>Consumer-side mirror of the history summary response.</summary>
public sealed record OperationSummaryDto(
    Guid Id, OperationType Type, OperationStatus Status, DateTimeOffset CreatedAt);
