using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.WebClient.Infrastructure;
using AgriConnect.WebClient.Models;
using AgriConnect.WebClient.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.WebClient.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController(AdminApi adminApi) : AppController
{
    public async Task<IActionResult> Dashboard() => View(await adminApi.GetAnalyticsAsync());

    public async Task<IActionResult> Users(string? role, string? search) =>
        View(new UsersViewModel(await adminApi.GetUsersAsync(role, search), role, search));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, bool isActive)
    {
        var user = await adminApi.SetUserStatusAsync(id, isActive);
        Success($"{user.FullName} has been {(isActive ? "activated" : "deactivated")}.");
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public IActionResult CreateOfficer() => View(new CreateOfficerRequest());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOfficer(CreateOfficerRequest model)
    {
        if (!await TryApiAsync(() => adminApi.CreateOfficerAsync(model))) return View(model);
        Success($"Officer account created for {model.FullName} ({model.Region}).");
        return RedirectToAction(nameof(Users), new { role = Roles.Officer });
    }

    public async Task<IActionResult> Activity(string? service) =>
        View(new ActivityViewModel(await adminApi.GetActivityAsync(service), service));
}
