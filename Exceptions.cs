namespace AgriConnect.Shared.Errors;

/// <summary>
/// Thrown by business logic to return a specific HTTP status with a readable message.
/// The global exception handler converts it to an RFC 7807 ProblemDetails response.
/// </summary>
public class ApiException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static ApiException NotFound(string what) => new(404, $"{what} was not found.");
    public static ApiException BadRequest(string message) => new(400, message);
    public static ApiException Conflict(string message) => new(409, message);
    public static ApiException Forbidden(string message) => new(403, message);
}

/// <summary>Raised when a call to another AgriConnect service fails or the service is unreachable.</summary>
public class DownstreamServiceException(string serviceName, int statusCode, string message)
    : Exception(message)
{
    public string ServiceName { get; } = serviceName;
    public int StatusCode { get; } = statusCode;
}
