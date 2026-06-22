using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Domain;

namespace Application.Tests.Api;

public sealed class OperationsApiTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record OpDto(Guid Id, OperationType Type, OperationStatus Status, string? Result);

    [Fact]
    public async Task Sync_Returns_Result_Inline()
    {
        await using var factory = new TestApiFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/operations/sync", new { type = "DataSync", payload = "{}" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<OpDto>(Json);
        Assert.Equal(OperationStatus.Completed, dto!.Status);
        Assert.False(string.IsNullOrWhiteSpace(dto.Result));
    }

    [Fact]
    public async Task Sync_Unsupported_Type_Returns_400()
    {
        await using var factory = new TestApiFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/operations/sync", new { type = 999 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_Returns_202_With_Handle()
    {
        await using var factory = new TestApiFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/operations", new { type = "ReportGeneration" });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var dto = await response.Content.ReadFromJsonAsync<OpDto>(Json);
        Assert.NotEqual(Guid.Empty, dto!.Id);
    }

    [Fact]
    public async Task Status_By_Id_And_404()
    {
        await using var factory = new TestApiFactory();
        var client = factory.CreateClient();

        var created = await client.PostAsJsonAsync("/api/operations", new { type = "WebhookDispatch" });
        var dto = await created.Content.ReadFromJsonAsync<OpDto>(Json);

        var found = await client.GetAsync($"/api/operations/{dto!.Id}");
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);

        var missing = await client.GetAsync($"/api/operations/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task History_Filters_And_Pages()
    {
        await using var factory = new TestApiFactory();
        var client = factory.CreateClient();

        for (var i = 0; i < 4; i++)
        {
            await client.PostAsJsonAsync("/api/operations", new { type = "DataSync" });
        }
        await client.PostAsJsonAsync("/api/operations", new { type = "FileImport" });

        var dataSync = await client.GetFromJsonAsync<List<OpDto>>(
            "/api/operations?type=DataSync&skip=0&take=50", Json);
        Assert.Equal(4, dataSync!.Count);
        Assert.All(dataSync, o => Assert.Equal(OperationType.DataSync, o.Type));

        var paged = await client.GetFromJsonAsync<List<OpDto>>(
            "/api/operations?type=DataSync&skip=2&take=2", Json);
        Assert.Equal(2, paged!.Count);
    }

    [Fact]
    public async Task Cancel_Returns_200_And_404()
    {
        await using var factory = new TestApiFactory();
        var client = factory.CreateClient();

        var created = await client.PostAsJsonAsync("/api/operations", new { type = "ExternalData" });
        var dto = await created.Content.ReadFromJsonAsync<OpDto>(Json);

        var cancel = await client.PostAsync($"/api/operations/{dto!.Id}/cancel", null);
        Assert.True(cancel.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict);

        var unknown = await client.PostAsync($"/api/operations/{Guid.NewGuid()}/cancel", null);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }
}
