namespace Application.Options;

/// <summary>Per-operation timeout budget.</summary>
public sealed class TimeoutOptions
{
    public const string SectionName = "Timeout";

    public TimeSpan OperationTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
