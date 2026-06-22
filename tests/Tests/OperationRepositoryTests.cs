using Application.Abstractions;
using Application.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Application.Tests;

public sealed class OperationRepositoryTests
{
    private static OperationDbContext NewContext() =>
        new(new DbContextOptionsBuilder<OperationDbContext>()
            .UseInMemoryDatabase($"ops-{Guid.NewGuid()}")
            .Options);

    [Fact]
    public async Task Add_Then_Get_RoundTrips()
    {
        await using var ctx = NewContext();
        IOperationRepository repo = new OperationRepository(ctx);
        var op = Operation.Create(OperationType.DataSync, "{}");

        await repo.AddAsync(op, CancellationToken.None);
        var fetched = await repo.GetByIdAsync(op.Id, CancellationToken.None);

        Assert.NotNull(fetched);
        Assert.Equal(op.Id, fetched!.Id);
        Assert.Equal(OperationType.DataSync, fetched.Type);
        Assert.Equal(OperationStatus.Pending, fetched.Status);
        Assert.Equal("{}", fetched.Payload);
    }

    [Fact]
    public async Task Update_Persists_Status_Change()
    {
        await using var ctx = NewContext();
        IOperationRepository repo = new OperationRepository(ctx);
        var op = Operation.Create(OperationType.ReportGeneration);
        await repo.AddAsync(op, CancellationToken.None);

        op.Start();
        op.Complete("result-payload");
        await repo.UpdateAsync(op, CancellationToken.None);

        var fetched = await repo.GetByIdAsync(op.Id, CancellationToken.None);
        Assert.Equal(OperationStatus.Completed, fetched!.Status);
        Assert.Equal("result-payload", fetched.Result);
        Assert.NotNull(fetched.ProcessingDuration);
    }

    [Fact]
    public async Task GetById_Unknown_Returns_Null()
    {
        await using var ctx = NewContext();
        IOperationRepository repo = new OperationRepository(ctx);
        Assert.Null(await repo.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task Query_Filters_And_Pages()
    {
        await using var ctx = NewContext();
        IOperationRepository repo = new OperationRepository(ctx);

        for (var i = 0; i < 5; i++)
        {
            await repo.AddAsync(Operation.Create(OperationType.DataSync), CancellationToken.None);
        }
        await repo.AddAsync(Operation.Create(OperationType.FileImport), CancellationToken.None);

        var dataSync = await repo.QueryAsync(
            status: null, type: OperationType.DataSync, skip: 0, take: 10, CancellationToken.None);
        Assert.Equal(5, dataSync.Count);
        Assert.All(dataSync, o => Assert.Equal(OperationType.DataSync, o.Type));

        var pending = await repo.QueryAsync(
            status: OperationStatus.Pending, type: null, skip: 0, take: 10, CancellationToken.None);
        Assert.Equal(6, pending.Count);

        var paged = await repo.QueryAsync(
            status: null, type: null, skip: 2, take: 2, CancellationToken.None);
        Assert.Equal(2, paged.Count);
    }
}
