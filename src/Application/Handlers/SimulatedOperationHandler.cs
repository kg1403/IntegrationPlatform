using Application.Abstractions;
using Application.Domain;
using Application.Options;
using Microsoft.Extensions.Options;

namespace Application.Handlers;

/// <summary>
/// Base class for the simulated per-type handlers: applies a configurable
/// delay, honours cancellation, and can be configured to fail (always or transiently).
/// </summary>
public abstract class SimulatedOperationHandler(IOptions<SimulatedHandlerOptions> options)
    : IOperationHandler
{
    public abstract OperationType Type { get; }

    /// <summary>Builds the success payload once the simulated work has run.</summary>
    protected abstract string BuildResult(Operation operation);

    public async Task<string> HandleAsync(Operation operation, CancellationToken cancellationToken)
    {
        var behavior = options.Value.For(Type);

        if (behavior.Delay > TimeSpan.Zero)
        {
            await Task.Delay(behavior.Delay, cancellationToken);
        }

        if (behavior.AlwaysFail)
        {
            throw new InvalidOperationException(
                $"Simulated permanent failure for {Type}.");
        }

        if (behavior.FailFirstAttempts > 0 && operation.AttemptCount <= behavior.FailFirstAttempts)
        {
            throw new InvalidOperationException(
                $"Simulated transient failure for {Type} on attempt {operation.AttemptCount}.");
        }

        return BuildResult(operation);
    }
}
