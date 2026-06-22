using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Consumer;

/// <summary>
/// Typed <see cref="HttpClient"/> wrapper over the public REST contract.
/// The consumer talks to the API only through this client.
/// </summary>
public sealed class OperationApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Runs an operation synchronously and returns its terminal result.</summary>
    public async Task<OperationDto> ExecuteSyncAsync(
        OperationType type, string? payload = null, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/operations/sync", new { type, payload }, Json, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OperationDto>(Json, cancellationToken))!;
    }

    /// <summary>Registers an operation for background execution and returns its Pending handle.</summary>
    public async Task<OperationDto> RegisterAsync(
        OperationType type, string? payload = null, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/operations", new { type, payload }, Json, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OperationDto>(Json, cancellationToken))!;
    }

    /// <summary>Polls an operation's status by id; null if unknown.</summary>
    public async Task<OperationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.GetAsync($"/api/operations/{id}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OperationDto>(Json, cancellationToken);
    }

    /// <summary>Lists operation history with optional filters and paging.</summary>
    public async Task<IReadOnlyList<OperationSummaryDto>> GetHistoryAsync(
        OperationStatus? status = null, OperationType? type = null,
        int skip = 0, int take = 50, CancellationToken cancellationToken = default)
    {
        var query = $"?skip={skip}&take={take}";
        if (status is not null)
        {
            query += $"&status={status}";
        }

        if (type is not null)
        {
            query += $"&type={type}";
        }

        return await httpClient.GetFromJsonAsync<List<OperationSummaryDto>>(
            "/api/operations" + query, Json, cancellationToken) ?? [];
    }

    /// <summary>Requests cancellation of a pending or in-flight operation.</summary>
    public async Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsync($"/api/operations/{id}/cancel", null, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    /// <summary>Polls until the operation reaches a terminal status or the timeout elapses.</summary>
    public async Task<OperationDto?> PollUntilTerminalAsync(
        Guid id, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        OperationDto? op = null;
        while (DateTimeOffset.UtcNow < deadline)
        {
            op = await GetAsync(id, cancellationToken);
            if (op is not null && op.IsTerminal)
            {
                return op;
            }

            await Task.Delay(100, cancellationToken);
        }

        return op;
    }
}
