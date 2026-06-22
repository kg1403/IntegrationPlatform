using Consumer;

namespace Application.Tests.Api;

public sealed class ConsumerTests
{
    [Fact]
    public async Task Consumer_Sync_Call_Observes_Result()
    {
        await using var factory = new TestApiFactory();
        var client = new OperationApiClient(factory.CreateClient());

        var op = await client.ExecuteSyncAsync(OperationType.DataSync, "{}");

        Assert.Equal(OperationStatus.Completed, op.Status);
        Assert.False(string.IsNullOrWhiteSpace(op.Result));
    }

    [Fact]
    public async Task Consumer_Register_Poll_Observes_Terminal()
    {
        await using var factory = new TestApiFactory();
        var client = new OperationApiClient(factory.CreateClient());

        var registered = await client.RegisterAsync(OperationType.ReportGeneration);
        Assert.Equal(OperationStatus.Pending, registered.Status);

        var terminal = await client.PollUntilTerminalAsync(registered.Id, TimeSpan.FromSeconds(10));

        Assert.NotNull(terminal);
        Assert.True(terminal!.IsTerminal);
        Assert.Equal(OperationStatus.Completed, terminal.Status);
    }

    [Fact]
    public async Task Consumer_Reads_History()
    {
        await using var factory = new TestApiFactory();
        var client = new OperationApiClient(factory.CreateClient());

        await client.ExecuteSyncAsync(OperationType.WebhookDispatch);
        var history = await client.GetHistoryAsync(take: 10);

        Assert.NotEmpty(history);
    }
}
