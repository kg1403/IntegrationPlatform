using System.Threading.Channels;
using Application.Abstractions;

namespace Infrastructure.Processing;

/// <summary>
/// In-process queue over an unbounded <see cref="Channel{T}"/> of operation ids.
/// The register endpoint is the sole producer; <c>OperationWorker</c> is the sole consumer.
/// </summary>
public sealed class ChannelOperationQueue : IOperationQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

    public ValueTask EnqueueAsync(Guid operationId, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(operationId, cancellationToken);

    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
