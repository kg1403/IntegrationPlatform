using Consumer;

var baseUrl = Environment.GetEnvironmentVariable("API_BASE_URL")
    ?? (args.Length > 0 ? args[0] : "http://localhost:5200");

using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
var client = new OperationApiClient(http);

Console.WriteLine($"Consumer targeting {baseUrl}");

await WaitForApiAsync(client, TimeSpan.FromSeconds(60));

var sync = await client.ExecuteSyncAsync(OperationType.DataSync, "{\"source\":\"demo\"}");
Console.WriteLine($"[sync]  {sync.Type} -> {sync.Status} ({sync.ProcessingDurationMs:F0} ms)");
Console.WriteLine($"        result: {sync.Result}");

var registered = await client.RegisterAsync(OperationType.ReportGeneration);
Console.WriteLine($"[async] registered {registered.Id} -> {registered.Status}");

var terminal = await client.PollUntilTerminalAsync(registered.Id, TimeSpan.FromSeconds(15));
Console.WriteLine($"[async] {registered.Id} -> {terminal?.Status}");

var history = await client.GetHistoryAsync(take: 10);
Console.WriteLine($"[hist]  {history.Count} recent operation(s)");

return terminal is { Status: OperationStatus.Completed } ? 0 : 1;

static async Task WaitForApiAsync(OperationApiClient apiClient, TimeSpan timeout)
{
    var deadline = DateTimeOffset.UtcNow + timeout;
    while (DateTimeOffset.UtcNow < deadline)
    {
        try
        {
            await apiClient.GetHistoryAsync(take: 1);
            return;
        }
        catch (HttpRequestException)
        {
            await Task.Delay(1000);
        }
    }

    throw new TimeoutException("API did not become reachable within the timeout.");
}
