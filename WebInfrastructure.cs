using System.Globalization;
using System.Security.Claims;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace AgriConnect.WebClient.Infrastructure;

/// <summary>Attaches the signed-in user's JWT (kept inside the auth cookie) to every gateway call.</summary>
public sealed class BearerTokenHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    public const string TokenClaim = "access_token";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = accessor.HttpContext?.User.FindFirstValue(TokenClaim);
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, ct);
    }
}

public static class SignInHelper
{
    public static Task SignInAsync(HttpContext http, LoginResponse login)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(AgriClaims.UserId, login.UserId.ToString()),
            new Claim(AgriClaims.Name, login.FullName),
            new Claim(AgriClaims.Email, login.Email),
            new Claim(AgriClaims.Role, login.Role),
            new Claim(AgriClaims.Region, login.Region),
            new Claim(BearerTokenHandler.TokenClaim, login.Token)
        ], CookieAuthenticationDefaults.AuthenticationScheme, AgriClaims.Name, AgriClaims.Role);

        return http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
            new AuthenticationProperties { ExpiresUtc = login.ExpiresAt, IsPersistent = false });
    }

    /// <summary>Where each role lands after login.</summary>
    public static string HomeController(string role) => role switch
    {
        Roles.Farmer => "Farmer",
        Roles.Supplier => "Supplier",
        Roles.Officer => "Officer",
        Roles.Admin => "Admin",
        _ => "Home"
    };
}

/// <summary>
/// Converts failed service calls into friendly UI behaviour:
/// 401 → sign out and go to login, anything else → error banner on the previous page.
/// </summary>
public sealed class ApiErrorFilter(ITempDataDictionaryFactory tempDataFactory) : IAsyncExceptionFilter
{
    public async Task OnExceptionAsync(ExceptionContext context)
    {
        if (context.Exception is not DownstreamServiceException ex) return;

        if (ex.StatusCode == 401)
        {
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl = context.HttpContext.Request.Path });
        }
        else
        {
            var tempData = tempDataFactory.GetTempData(context.HttpContext);
            tempData["Error"] = ex.Message;
            var referer = context.HttpContext.Request.Headers.Referer.ToString();
            context.Result = HttpMethods.IsPost(context.HttpContext.Request.Method) && !string.IsNullOrEmpty(referer)
                ? new RedirectResult(referer)
                : new ViewResult { ViewName = "ServiceError" };
        }
        context.ExceptionHandled = true;
    }
}

/// <summary>Base controller with helpers for flash messages and form submissions.</summary>
public abstract class AppController : Controller
{
    protected void Success(string message) => TempData["Success"] = message;

    /// <summary>
    /// Runs an API call for a form post. Business errors (4xx) are shown on the form itself so the user keeps their input.
    /// </summary>
    protected async Task<bool> TryApiAsync(Func<Task> call)
    {
        if (!ModelState.IsValid) return false;
        try
        {
            await call();
            return true;
        }
        catch (DownstreamServiceException ex) when (ex.StatusCode is >= 400 and < 500 and not 401)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return false;
        }
    }
}

/// <summary>Formatting helpers used by the Razor views.</summary>
public static class Ui
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");

    public static string Lkr(decimal amount) => "LKR " + amount.ToString("N2", Culture);
    public static string Qty(decimal value) => value.ToString("0.##", Culture);
    public static string Date(DateTime value) => value.ToString("dd MMM yyyy", Culture);

    /// <summary>Timestamps are stored in UTC by the services.</summary>
    public static string Stamp(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime().ToString("dd MMM yyyy, HH:mm", Culture);

    public static string Badge(object status) => status.ToString() switch
    {
        "Submitted" or "Pending" or "Scheduled" => "text-bg-warning",
        "Approved" or "Accepted" or "Delivered" or "Completed" => "text-bg-success",
        "Rejected" or "Cancelled" or "Withdrawn" => "text-bg-danger",
        "Ordered" or "Dispatched" or "InTransit" => "text-bg-primary",
        _ => "text-bg-secondary"
    };

    public static string Words(object status) => status.ToString() == "InTransit" ? "In transit" : status.ToString() ?? "";
}
