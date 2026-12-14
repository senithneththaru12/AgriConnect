using AgriConnect.WebClient.Infrastructure;
using AgriConnect.WebClient.Models;
using AgriConnect.WebClient.Services;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.WebClient.Controllers;

public class HomeController(FarmerApi farmerApi) : AppController
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Dashboard", SignInHelper.HomeController(User.GetRole()));
        return View();
    }

    /// <summary>Public crop marketplace - buyers and suppliers browse listings and contact farmers.</summary>
    public async Task<IActionResult> Marketplace(string? search, string? region)
    {
        var listings = await farmerApi.BrowseCropsAsync(search, region);
        return View(new MarketplaceViewModel(listings, search, region));
    }

    public IActionResult Error() => View("ServiceError");
}
