using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace AgriConnect.Shared.Errors;

/// <summary>Maps exceptions to consistent ProblemDetails responses for every service.</summary>
public sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, detail) = exception switch
        {
            ApiException api => (api.StatusCode, "Request could not be completed", api.Message),
            // A 4xx from another service is a business rule failure - pass it through. Anything else is a gateway error.
            DownstreamServiceException ds when ds.StatusCode is >= 400 and < 500 =>
                (ds.StatusCode, $"{ds.ServiceName} service rejected the request", ds.Message),
            DownstreamServiceException ds =>
                (StatusCodes.Status502BadGateway, $"{ds.ServiceName} service unavailable", ds.Message),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error", "An unexpected error occurred.")
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled error processing {Path}", context.Request.Path);

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail }
        });
    }
}
