namespace Application.Options;

/// <summary>Retry policy budget applied before an operation is marked Failed.</summary>
public sealed class RetryOptions
{
    public const string SectionName = "Retry";

    /// <summary>Number of retries after the first attempt (0 = single attempt).</summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>Base backoff delay between attempts.</summary>
    public TimeSpan BaseDelay { get; set; } = TimeSpan.FromMilliseconds(50);
}
