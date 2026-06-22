using Application.Domain;

namespace Application.Options;

/// <summary>Per-operation-type simulation behaviour.</summary>
public sealed class SimulatedHandlerOptions
{
    public const string SectionName = "SimulatedHandlers";

    /// <summary>Behaviour overrides keyed by operation type.</summary>
    public Dictionary<OperationType, HandlerBehavior> Behaviors { get; set; } = new();

    /// <summary>Fallback behaviour when a type has no explicit override.</summary>
    public HandlerBehavior Default { get; set; } = new();

    public HandlerBehavior For(OperationType type) =>
        Behaviors.TryGetValue(type, out var behavior) ? behavior : Default;
}

/// <summary>Configurable simulated behaviour for a single operation type.</summary>
public sealed class HandlerBehavior
{
    /// <summary>Artificial processing delay (honours cancellation).</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(50);

    /// <summary>When true the handler always throws.</summary>
    public bool AlwaysFail { get; set; }

    /// <summary>Throw on the first N attempts (transient failure), then succeed. Drives retry tests.</summary>
    public int FailFirstAttempts { get; set; }
}
