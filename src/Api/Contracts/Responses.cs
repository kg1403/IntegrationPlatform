using Application.Domain;

namespace Api.Contracts;

/// <summary>Full operation projection returned by sync/register/status endpoints.</summary>
public sealed record OperationResponse(
    Guid Id,
    OperationType Type,
    OperationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    double? ProcessingDurationMs,
    string? Result,
    string? ErrorMessage,
    bool IsTimedOut,
    int AttemptCount)
{
    public static OperationResponse From(Operation o) => new(
        o.Id, o.Type, o.Status, o.CreatedAt, o.StartedAt, o.CompletedAt,
        o.ProcessingDuration?.TotalMilliseconds, o.Result, o.ErrorMessage,
        o.IsTimedOut, o.AttemptCount);
}

/// <summary>Compact operation projection returned by the history/list endpoint.</summary>
public sealed record OperationSummaryResponse(
    Guid Id,
    OperationType Type,
    OperationStatus Status,
    DateTimeOffset CreatedAt)
{
    public static OperationSummaryResponse From(Operation o) =>
        new(o.Id, o.Type, o.Status, o.CreatedAt);
}
