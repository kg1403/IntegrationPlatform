using System.Net;
using System.Text.Json;

namespace Application.Tests.Api;

public sealed class SwaggerTests
{
    [Fact]
    public async Task OpenApi_Document_Lists_All_Endpoints()
    {
        await using var factory = new TestApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = doc.RootElement.GetProperty("paths");

        Assert.True(paths.TryGetProperty("/api/operations/sync", out var sync));
        Assert.True(sync.TryGetProperty("post", out _));

        Assert.True(paths.TryGetProperty("/api/operations", out var root));
        Assert.True(root.TryGetProperty("post", out _));
        Assert.True(root.TryGetProperty("get", out _));

        Assert.True(paths.TryGetProperty("/api/operations/{id}", out var byId));
        Assert.True(byId.TryGetProperty("get", out _));

        Assert.True(paths.TryGetProperty("/api/operations/{id}/cancel", out var cancel));
        Assert.True(cancel.TryGetProperty("post", out _));

        var schemas = doc.RootElement.GetProperty("components").GetProperty("schemas");
        Assert.True(schemas.TryGetProperty("SyncOperationRequest", out _));
        Assert.True(schemas.TryGetProperty("RegisterOperationRequest", out _));
        Assert.True(schemas.TryGetProperty("OperationResponse", out _));
        Assert.True(schemas.TryGetProperty("OperationSummaryResponse", out _));
    }
}
