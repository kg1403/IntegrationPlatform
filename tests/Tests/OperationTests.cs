using Application.Domain;

namespace Application.Tests;

public sealed class OperationTests
{
    [Fact]
    public void Create_Sets_Defaults()
    {
        var before = DateTimeOffset.UtcNow;
        var op = Operation.Create(OperationType.DataSync, payload: "{}");
        var after = DateTimeOffset.UtcNow;

        Assert.NotEqual(Guid.Empty, op.Id);
        Assert.Equal(OperationType.DataSync, op.Type);
        Assert.Equal(OperationStatus.Pending, op.Status);
        Assert.InRange(op.CreatedAt, before, after);
        Assert.Equal("{}", op.Payload);
        Assert.Null(op.StartedAt);
        Assert.Null(op.CompletedAt);
        Assert.Null(op.Result);
        Assert.Equal(0, op.AttemptCount);
    }

    [Fact]
    public void Create_Generates_Unique_Ids()
    {
        var a = Operation.Create(OperationType.FileImport);
        var b = Operation.Create(OperationType.FileImport);
        Assert.NotEqual(a.Id, b.Id);
    }

    [Fact]
    public void Lifecycle_Completed_Records_Result_And_Duration()
    {
        var op = Operation.Create(OperationType.ReportGeneration);
        op.Start();
        Assert.Equal(OperationStatus.Processing, op.Status);
        Assert.NotNull(op.StartedAt);

        op.Complete("done");
        Assert.Equal(OperationStatus.Completed, op.Status);
        Assert.Equal("done", op.Result);
        Assert.NotNull(op.CompletedAt);
        Assert.NotNull(op.ProcessingDuration);
        Assert.True(op.ProcessingDuration >= TimeSpan.Zero);
    }

    [Fact]
    public void Lifecycle_Failed_Records_Error()
    {
        var op = Operation.Create(OperationType.WebhookDispatch);
        op.Start();
        op.RecordAttempt();
        op.Fail("boom");

        Assert.Equal(OperationStatus.Failed, op.Status);
        Assert.Equal("boom", op.ErrorMessage);
        Assert.Equal(1, op.AttemptCount);
        Assert.NotNull(op.CompletedAt);
    }

    [Fact]
    public void Lifecycle_TimedOut_Sets_Flag()
    {
        var op = Operation.Create(OperationType.ExternalData);
        op.Start();
        op.TimeOut("exceeded 1s");

        Assert.Equal(OperationStatus.TimedOut, op.Status);
        Assert.True(op.IsTimedOut);
        Assert.Equal("exceeded 1s", op.ErrorMessage);
    }

    [Fact]
    public void Pending_Can_Be_Cancelled()
    {
        var op = Operation.Create(OperationType.DataSync);
        op.Cancel();
        Assert.Equal(OperationStatus.Cancelled, op.Status);
    }

    [Fact]
    public void Processing_Can_Be_Cancelled()
    {
        var op = Operation.Create(OperationType.DataSync);
        op.Start();
        op.Cancel();
        Assert.Equal(OperationStatus.Cancelled, op.Status);
    }

    [Theory]
    [InlineData(true)] 
    [InlineData(false)]
    public void Terminal_Transitions_Require_Processing(bool complete)
    {
        var op = Operation.Create(OperationType.DataSync);
        Assert.Throws<InvalidOperationException>(() =>
        {
            if (complete) op.Complete("x"); else op.Fail("x");
        });
    }

    [Fact]
    public void Terminal_Operation_Is_Immutable()
    {
        var op = Operation.Create(OperationType.DataSync);
        op.Start();
        op.Complete("ok");

        Assert.Throws<InvalidOperationException>(() => op.Start());
        Assert.Throws<InvalidOperationException>(() => op.Fail("x"));
        Assert.Throws<InvalidOperationException>(() => op.Cancel());
    }
}
