namespace Application.Options;

/// <summary>Background worker concurrency settings.</summary>
public sealed class ProcessingOptions
{
    public const string SectionName = "Processing";

    /// <summary>Maximum number of operations processed concurrently (default 4).</summary>
    public int MaxDegreeOfParallelism { get; set; } = 4;
}
