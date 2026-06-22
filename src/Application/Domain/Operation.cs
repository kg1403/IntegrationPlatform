namespace Application.Domain;

/// <summary>
/// The integration operation aggregate. Owns the status lifecycle and enforces
/// valid transitions: Pending → Processing → Completed / Failed / TimedOut / Cancelled.
/// Pending may also transition directly to Cancelled.
/// </summary>
public sealed class Operation
{
    // Parameterless ctor for EF Core materialisation.
    private Operation()
    {
    }

    public Guid Id { get; private set; }

    public OperationType Type { get; private set; }

    public OperationStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public TimeSpan? ProcessingDuration { get; private set; }

    /// <summary>Optional serialized request payload supplied by the caller.</summary>
    public string? Payload { get; private set; }

    /// <summary>Serialized result payload when the operation completes.</summary>
    public string? Result { get; private set; }

    public string? ErrorMessage { get; private set; }

    public bool IsTimedOut { get; private set; }

    public int AttemptCount { get; private set; }

    /// <summary>Factory: a new operation starts Pending with a fresh id and timestamp.</summary>
    public static Operation Create(OperationType type, string? payload = null) => new()
    {
        Id = Guid.NewGuid(),
        Type = type,
        Status = OperationStatus.Pending,
        CreatedAt = DateTimeOffset.UtcNow,
        Payload = payload
    };

    /// <summary>Records a processing attempt (used by the retry policy).</summary>
    public void RecordAttempt() => AttemptCount++;

    /// <summary>Pending → Processing.</summary>
    public void Start()
    {
        EnsureStatus(OperationStatus.Pending, nameof(Start));
        Status = OperationStatus.Processing;
        StartedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Processing → Completed, recording the result and duration.</summary>
    public void Complete(string? result)
    {
        EnsureStatus(OperationStatus.Processing, nameof(Complete));
        Result = result;
        Finish(OperationStatus.Completed);
    }

    /// <summary>Processing → Failed, persisting the error.</summary>
    public void Fail(string error)
    {
        EnsureStatus(OperationStatus.Processing, nameof(Fail));
        ErrorMessage = error;
        Finish(OperationStatus.Failed);
    }

    /// <summary>Processing → TimedOut, persisting timeout details.</summary>
    public void TimeOut(string detail)
    {
        EnsureStatus(OperationStatus.Processing, nameof(TimeOut));
        IsTimedOut = true;
        ErrorMessage = detail;
        Finish(OperationStatus.TimedOut);
    }

    /// <summary>Pending or Processing → Cancelled.</summary>
    public void Cancel()
    {
        if (Status is not (OperationStatus.Pending or OperationStatus.Processing))
        {
            throw new InvalidOperationException(
                $"Cannot cancel an operation in status {Status}.");
        }

        Finish(OperationStatus.Cancelled);
    }

    private void Finish(OperationStatus terminal)
    {
        Status = terminal;
        CompletedAt = DateTimeOffset.UtcNow;
        ProcessingDuration = CompletedAt - (StartedAt ?? CompletedAt);
    }

    private void EnsureStatus(OperationStatus expected, string action)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException(
                $"{action} requires status {expected} but operation is {Status}.");
        }
    }
}
