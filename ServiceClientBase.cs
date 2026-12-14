using System.Net.Http.Json;
using System.Text.Json;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Json;

namespace AgriConnect.Shared.Http;

/// <summary>
/// Reusable base for every typed HTTP client in the solution (service-to-service clients
/// and the web client's gateway clients). Handles JSON, error translation and outages in one place.
/// </summary>
public abstract class ServiceClientBase(HttpClient http, string serviceName)
{
    protected HttpClient Http { get; } = http;
    protected string ServiceName { get; } = serviceName;

    protected Task<T> GetAsync<T>(string url, CancellationToken ct = default) =>
        SendAsync<T>(() => Http.GetAsync(url, ct), ct);

    protected Task<TResponse> PostAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct = default) =>
        SendAsync<TResponse>(() => Http.PostAsJsonAsync(url, body, AgriJson.Options, ct), ct);

    protected Task PostAsync<TRequest>(string url, TRequest body, CancellationToken ct = default) =>
        SendAsync(() => Http.PostAsJsonAsync(url, body, AgriJson.Options, ct));

    protected Task<TResponse> PutAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct = default) =>
        SendAsync<TResponse>(() => Http.PutAsJsonAsync(url, body, AgriJson.Options, ct), ct);

    protected Task PutAsync<TRequest>(string url, TRequest body, CancellationToken ct = default) =>
        SendAsync(() => Http.PutAsJsonAsync(url, body, AgriJson.Options, ct));

    protected Task DeleteAsync(string url, CancellationToken ct = default) =>
        SendAsync(() => Http.DeleteAsync(url, ct));

    private async Task<T> SendAsync<T>(Func<Task<HttpResponseMessage>> send, CancellationToken ct)
    {
        using var response = await SendAsync(send);
        var result = await response.Content.ReadFromJsonAsync<T>(AgriJson.Options, ct);
        return result ?? throw new DownstreamServiceException(ServiceName, 502, $"{ServiceName} returned an empty response.");
    }

    private async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        HttpResponseMessage response;
        try
        {
            response = await send();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException
                                       or Polly.CircuitBreaker.BrokenCircuitException or Polly.Timeout.TimeoutRejectedException)
        {
            throw new DownstreamServiceException(ServiceName, 503,
                $"The {ServiceName} service is currently unavailable. Please try again shortly.");
        }

        if (response.IsSuccessStatusCode) return response;

        var message = await ReadErrorMessageAsync(response);
        var status = (int)response.StatusCode;
        response.Dispose();
        throw new DownstreamServiceException(ServiceName, status, message);
    }

    /// <summary>Extracts a human readable message from a ProblemDetails / ValidationProblemDetails body.</summary>
    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        var fallback = $"Request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).";
        try
        {
            var body = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(body)) return fallback;

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(p => p.Value.EnumerateArray().Select(v => v.GetString()))
                    .Where(m => !string.IsNullOrWhiteSpace(m));
                return string.Join(" ", messages);
            }
            if (root.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } d) return d;
            if (root.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } t) return t;
            return fallback;
        }
        catch (JsonException)
        {
            return fallback;
        }
    }
}
