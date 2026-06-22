namespace Application.Services;

/// <summary>Result of a cancel request, mapped to HTTP status codes by the controller.</summary>
public enum CancelOutcome
{
    /// <summary>No operation with that id (→ 404).</summary>
    NotFound,

    /// <summary>The operation was Pending or Processing and is now cancelling/cancelled (→ 202/200).</summary>
    Cancelled,

    /// <summary>The operation already reached a terminal state (→ 409).</summary>
    AlreadyTerminal
}
