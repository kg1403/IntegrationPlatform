using Application.Abstractions;
using Application.Domain;
using Application.Handlers;
using Application.Options;

namespace Application.Tests;

public sealed class HandlerTests
{
    private static IOperationHandler[] AllHandlers(SimulatedHandlerOptions options)
    {
        var opt = Microsoft.Extensions.Options.Options.Create(options);
        return
        [
            new DataSyncHandler(opt),
            new FileImportHandler(opt),
            new ReportGenerationHandler(opt),
            new WebhookDispatchHandler(opt),
            new ExternalDataHandler(opt)
        ];
    }

    [Fact]
    public void Dispatcher_Resolves_Every_Type()
    {
        var dispatcher = new OperationHandlerDispatcher(AllHandlers(new SimulatedHandlerOptions()));

        foreach (var type in Enum.GetValues<OperationType>())
        {
            var handler = dispatcher.Resolve(type);
            Assert.Equal(type, handler.Type);
        }
    }

    [Fact]
    public void Dispatcher_Unknown_Type_Throws()
    {
        var dispatcher = new OperationHandlerDispatcher([new DataSyncHandler(
            Microsoft.Extensions.Options.Options.Create(new SimulatedHandlerOptions()))]);

        Assert.Throws<NotSupportedException>(() => dispatcher.Resolve(OperationType.FileImport));
    }

    [Fact]
    public async Task Handler_Configured_To_Fail_Throws()
    {
        var options = new SimulatedHandlerOptions();
        options.Behaviors[OperationType.DataSync] = new HandlerBehavior { AlwaysFail = true };
        var handler = new DataSyncHandler(Microsoft.Extensions.Options.Options.Create(options));
        var op = Operation.Create(OperationType.DataSync);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(op, CancellationToken.None));
    }

    [Fact]
    public async Task Handler_Honours_Cancellation()
    {
        var options = new SimulatedHandlerOptions();
        options.Behaviors[OperationType.ExternalData] =
            new HandlerBehavior { Delay = TimeSpan.FromSeconds(30) };
        var handler = new ExternalDataHandler(Microsoft.Extensions.Options.Options.Create(options));
        var op = Operation.Create(OperationType.ExternalData);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAsync<TaskCanceledException>(() => handler.HandleAsync(op, cts.Token));
    }

    [Fact]
    public async Task Handler_Returns_Result()
    {
        var options = new SimulatedHandlerOptions();
        options.Behaviors[OperationType.WebhookDispatch] =
            new HandlerBehavior { Delay = TimeSpan.Zero };
        var handler = new WebhookDispatchHandler(Microsoft.Extensions.Options.Options.Create(options));
        var op = Operation.Create(OperationType.WebhookDispatch);

        var result = await handler.HandleAsync(op, CancellationToken.None);
        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task Handler_Transient_Failure_Then_Success()
    {
        var options = new SimulatedHandlerOptions();
        options.Behaviors[OperationType.FileImport] =
            new HandlerBehavior { Delay = TimeSpan.Zero, FailFirstAttempts = 1 };
        var handler = new FileImportHandler(Microsoft.Extensions.Options.Options.Create(options));
        var op = Operation.Create(OperationType.FileImport);

        op.RecordAttempt();
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(op, CancellationToken.None));

        op.RecordAttempt();
        var result = await handler.HandleAsync(op, CancellationToken.None);
        Assert.False(string.IsNullOrWhiteSpace(result));
    }
}
