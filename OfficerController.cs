using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.WebClient.Infrastructure;
using AgriConnect.WebClient.Models;
using AgriConnect.WebClient.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.WebClient.Controllers;

[Authorize(Roles = Roles.Officer)]
public class OfficerController(OfficerApi officerApi) : AppController
{
    public async Task<IActionResult> Dashboard()
    {
        ViewBag.Profile = await officerApi.GetProfileAsync();
        return View(await officerApi.GetDashboardAsync());
    }

    public async Task<IActionResult> Pending() => View(await officerApi.GetPendingAsync());

    public async Task<IActionResult> History() => View(await officerApi.GetHistoryAsync());

    [HttpGet]
    public async Task<IActionResult> Review(int id) =>
        View(new ReviewViewModel { Detail = await officerApi.GetVerificationAsync(id) });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, [Bind(Prefix = "Decision")] VerificationDecisionRequest model)
    {
        if (await TryApiAsync(() => officerApi.DecideAsync(id, model)))
        {
            Success(model.Approved ? "Request approved. The farmer can now confirm an order." : "Request rejected. The farmer has been notified.");
            return RedirectToAction(nameof(Pending));
        }
        return View(new ReviewViewModel { Detail = await officerApi.GetVerificationAsync(id), Decision = model });
    }

    public async Task<IActionResult> Compliance() => View(await officerApi.GetComplianceAsync());

    [HttpGet]
    public async Task<IActionResult> Recommendations() => View(await BuildRecommendationsAsync(new RecommendationRequest()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Recommendations([Bind(Prefix = "Form")] RecommendationRequest model)
    {
        if (await TryApiAsync(() => officerApi.CreateRecommendationAsync(model)))
        {
            Success("Recommendation sent.");
            return RedirectToAction(nameof(Recommendations));
        }
        return View(await BuildRecommendationsAsync(model));
    }

    private async Task<OfficerRecommendationsViewModel> BuildRecommendationsAsync(RecommendationRequest form) => new()
    {
        Sent = await officerApi.GetMyRecommendationsAsync(),
        Farmers = await officerApi.GetFarmersAsync(),
        Form = form
    };
}
