using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AgriConnect.Shared.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AgriConnect.Shared.Security;

/// <summary>Claim names carried in the AgriConnect JWT.</summary>
public static class AgriClaims
{
    public const string UserId = "sub";
    public const string Name = "name";
    public const string Email = "email";
    public const string Role = "role";
    public const string Region = "region";
}

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "AgriConnect.AdminService";
    public string Audience { get; set; } = "AgriConnect";
    public string SigningKey { get; set; } = "";
    public int ExpiryMinutes { get; set; } = 240;
}

public sealed class InternalApiOptions
{
    public const string SectionName = "InternalApi";
    public const string HeaderName = "X-Internal-Api-Key";
    public string Key { get; set; } = "";
}

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(AgriClaims.UserId), out var id)
            ? id
            : throw new ApiException(401, "The access token does not contain a user id.");

    public static string GetFullName(this ClaimsPrincipal user) => user.FindFirstValue(AgriClaims.Name) ?? "";
    public static string GetEmail(this ClaimsPrincipal user) => user.FindFirstValue(AgriClaims.Email) ?? "";
    public static string GetRegion(this ClaimsPrincipal user) => user.FindFirstValue(AgriClaims.Region) ?? "";
    public static string GetRole(this ClaimsPrincipal user) => user.FindFirstValue(AgriClaims.Role) ?? "";
}

/// <summary>
/// Protects service-to-service endpoints. Callers must send the shared key in the
/// X-Internal-Api-Key header. These routes are also not exposed by the API gateway.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class InternalApiAttribute : Attribute, IAuthorizationFilter, IAllowAnonymous
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var expected = context.HttpContext.RequestServices
            .GetRequiredService<IOptions<InternalApiOptions>>().Value.Key;
        var supplied = context.HttpContext.Request.Headers[InternalApiOptions.HeaderName].ToString();

        var valid = !string.IsNullOrEmpty(expected)
                    && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(supplied));
        if (!valid)
            context.Result = new UnauthorizedObjectResult(new ProblemDetails
            {
                Status = 401,
                Title = "Internal API key missing or invalid"
            });
    }
}
