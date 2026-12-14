using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.WebClient.Infrastructure;
using AgriConnect.WebClient.Models;
using AgriConnect.WebClient.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.WebClient.Controllers;

[Authorize(Roles = Roles.Farmer)]
public class FarmerController(FarmerApi farmerApi, OfficerApi officerApi) : AppController
{
    public async Task<IActionResult> Dashboard()
    {
        ViewBag.Profile = await farmerApi.GetProfileAsync();
        ViewBag.Recommendations = (await officerApi.GetRecommendationsForFarmerAsync()).Take(3).ToList();
        return View(await farmerApi.GetDashboardAsync());
    }

    // ----- Supply requests -----

    public async Task<IActionResult> Requests() => View(await farmerApi.GetMyRequestsAsync());

    [HttpGet]
    public IActionResult NewRequest() => View(new CreateSupplyRequestRequest());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NewRequest(CreateSupplyRequestRequest model)
    {
        SupplyRequestDto? created = null;
        if (!await TryApiAsync(async () => created = await farmerApi.CreateRequestAsync(model))) return View(model);
        Success($"Request #{created!.Id} submitted. Suppliers and your agriculture officer have been notified.");
        return RedirectToAction(nameof(RequestDetails), new { id = created.Id });
    }

    public async Task<IActionResult> RequestDetails(int id)
    {
        var request = await farmerApi.GetRequestAsync(id);
        var quotations = await farmerApi.GetQuotationsAsync(id);
        var order = request.Status is SupplyRequestStatus.Ordered or SupplyRequestStatus.Completed
            ? (await farmerApi.GetOrdersAsync()).FirstOrDefault(o => o.SupplyRequestId == id)
            : null;
        return View(new RequestDetailsViewModel(request, quotations, order));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmOrder(int id, int quotationId)
    {
        var order = await farmerApi.ConfirmOrderAsync(id, quotationId);
        Success($"Order #{order.Id} confirmed with {order.SupplierName} for {Ui.Lkr(order.TotalAmount)}.");
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelRequest(int id)
    {
        await farmerApi.CancelRequestAsync(id);
        Success($"Request #{id} cancelled.");
        return RedirectToAction(nameof(Requests));
    }

    public async Task<IActionResult> Orders() => View(await farmerApi.GetOrdersAsync());

    // ----- Crop listings -----

    public async Task<IActionResult> Crops() => View(await farmerApi.GetMyCropsAsync());

    [HttpGet]
    public async Task<IActionResult> CropForm(int? id)
    {
        if (id is null)
        {
            var profile = await farmerApi.GetProfileAsync();
            return View(new CropListingRequest { Location = profile.Address });
        }
        var c = await farmerApi.GetCropAsync(id.Value);
        ViewBag.Id = id;
        return View(new CropListingRequest
        {
            CropName = c.CropName, Variety = c.Variety, Quantity = c.Quantity, Unit = c.Unit, PricePerUnit = c.PricePerUnit,
            HarvestDate = c.HarvestDate, Location = c.Location, Description = c.Description, IsAvailable = c.IsAvailable
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CropForm(int? id, CropListingRequest model)
    {
        ViewBag.Id = id;
        var ok = await TryApiAsync(() => id is null ? farmerApi.CreateCropAsync(model) : farmerApi.UpdateCropAsync(id.Value, model));
        if (!ok) return View(model);
        Success(id is null ? $"{model.CropName} is now listed on the marketplace." : "Listing updated.");
        return RedirectToAction(nameof(Crops));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCrop(int id)
    {
        await farmerApi.DeleteCropAsync(id);
        Success("Listing removed.");
        return RedirectToAction(nameof(Crops));
    }

    public async Task<IActionResult> Recommendations() => View(await officerApi.GetRecommendationsForFarmerAsync());
}
