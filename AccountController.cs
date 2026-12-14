using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.WebClient.Infrastructure;
using AgriConnect.WebClient.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.WebClient.Controllers;

public class AccountController(AuthApi auth, FarmerApi farmerApi, SupplierApi supplierApi) : AppController
{
    [HttpGet]
    public IActionResult Login(string? returnUrl) => View(new LoginRequest());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequest model, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var login = await auth.LoginAsync(model);
            await SignInHelper.SignInAsync(HttpContext, login);
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction("Dashboard", SignInHelper.HomeController(login.Role));
        }
        catch (DownstreamServiceException ex) when (ex.StatusCode is 401 or 403)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult RegisterFarmer() => View(new FarmerRegistrationRequest());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterFarmer(FarmerRegistrationRequest model)
    {
        if (!await TryApiAsync(() => farmerApi.RegisterAsync(model))) return View(model);
        return await SignInAfterRegistration(model.Email, model.Password);
    }

    [HttpGet]
    public IActionResult RegisterSupplier() => View(new SupplierRegistrationRequest());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterSupplier(SupplierRegistrationRequest model)
    {
        if (!await TryApiAsync(() => supplierApi.RegisterAsync(model))) return View(model);
        return await SignInAfterRegistration(model.Email, model.Password);
    }

    public IActionResult AccessDenied() => View();

    private async Task<IActionResult> SignInAfterRegistration(string email, string password)
    {
        var login = await auth.LoginAsync(new LoginRequest { Email = email, Password = password });
        await SignInHelper.SignInAsync(HttpContext, login);
        Success("Welcome to AgriConnect! Your account has been created.");
        return RedirectToAction("Dashboard", SignInHelper.HomeController(login.Role));
    }
}
