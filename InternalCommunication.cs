using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgriConnect.Shared.Http;

/// <summary>Base URLs of the other services (service registry, read from configuration).</summary>
public sealed class ServiceEndpointOptions
{
    public const string SectionName = "ServiceEndpoints";
    public string Admin { get; set; } = "http://localhost:5001";
    public string Farmer { get; set; } = "http://localhost:5002";
    public string Supplier { get; set; } = "http://localhost:5003";
    public string Officer { get; set; } = "http://localhost:5004";

    public string Get(string service) => service switch
    {
        "Admin" => Admin,
        "Farmer" => Farmer,
        "Supplier" => Supplier,
        "Officer" => Officer,
        _ => throw new ArgumentOutOfRangeException(nameof(service), service, "Unknown service")
    };
}

/// <summary>Name of the service currently running (used for activity logs).</summary>
public sealed record ServiceIdentity(string Name);

/// <summary>Adds the shared internal API key to every outgoing service-to-service request.</summary>
public sealed class InternalApiKeyHandler(IOptions<InternalApiOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.Remove(InternalApiOptions.HeaderName);
        request.Headers.Add(InternalApiOptions.HeaderName, options.Value.Key);
        return base.SendAsync(request, ct);
    }
}

/// <summary>Sends audit events to the Admin service for platform monitoring.</summary>
public interface IActivityLogger
{
    Task LogAsync(int? userId, string action, string details = "");
}

/// <summary>
/// Remote activity logger. Logging is best-effort: if the Admin service is down the
/// business operation must still succeed, so failures are only written to the local log.
/// </summary>
public sealed class RemoteActivityLogger(HttpClient http, ServiceIdentity identity, ILogger<RemoteActivityLogger> logger)
    : ServiceClientBase(http, "Admin"), IActivityLogger
{
    public async Task LogAsync(int? userId, string action, string details = "")
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await PostAsync("api/internal/activity", new ActivityLogRequest
            {
                ServiceName = identity.Name,
                UserId = userId,
                Action = action,
                Details = details
            }, cts.Token);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not send activity '{Action}' to the Admin service", action);
        }
    }
}
