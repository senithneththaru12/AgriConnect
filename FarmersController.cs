using AgriConnect.FarmerService.Clients;
using AgriConnect.FarmerService.Data;
using AgriConnect.FarmerService.Services;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.FarmerService.Controllers;

[ApiController]
[Route("api/farmers")]
public class FarmersController(FarmerDbContext db, AdminClient admin, IActivityLogger activity) : ControllerBase
{
    /// <summary>
    /// Farmer self-registration: creates the login account in the Admin service, then the farmer profile here.
    /// If saving the profile fails the account is deleted again (compensating transaction).
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<FarmerProfileDto>> Register(FarmerRegistrationRequest request)
    {
        var account = await admin.CreateUserAsync(new CreateUserRequest
        {
            FullName = request.FullName, Email = request.Email, Password = request.Password,
            Phone = request.Phone, Region = request.Region, Role = Roles.Farmer
        });

        var farmer = new Farmer
        {
            UserId = account.UserId,
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Phone = request.Phone.Trim(),
            Region = request.Region,
            FarmName = request.FarmName.Trim(),
            LandSizeAcres = request.LandSizeAcres,
            Address = request.Address.Trim()
        };
        try
        {
            db.Farmers.Add(farmer);
            await db.SaveChangesAsync();
        }
        catch
        {
            await admin.DeleteUserAsync(account.UserId);
            throw;
        }

        await activity.LogAsync(farmer.UserId, "FarmerRegistered", $"{farmer.FarmName}, {farmer.Region}");
        return CreatedAtAction(nameof(Me), farmer.ToDto());
    }

    [HttpGet("me")]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<ActionResult<FarmerProfileDto>> Me() =>
        (await db.Farmers.FindAsync(User.GetUserId()) ?? throw ApiException.NotFound("Farmer profile")).ToDto();

    [HttpGet("dashboard")]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<ActionResult<FarmerDashboardDto>> Dashboard()
    {
        var farmerId = User.GetUserId();
        var requests = await db.SupplyRequests.AsNoTracking().Include(r => r.Farmer)
            .Where(r => r.FarmerId == farmerId).OrderByDescending(r => r.Id).ToListAsync();
        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.FarmerId == farmerId).OrderByDescending(o => o.Id).ToListAsync();
        var activeListings = await db.CropListings.CountAsync(c => c.FarmerId == farmerId && c.IsAvailable);

        return new FarmerDashboardDto(
            TotalRequests: requests.Count,
            PendingRequests: requests.Count(r => r.Status == SupplyRequestStatus.Submitted),
            ApprovedRequests: requests.Count(r => r.Status == SupplyRequestStatus.Approved),
            ActiveOrders: orders.Count(o => o.DeliveryStatus is not (DeliveryStatus.Delivered or DeliveryStatus.Cancelled)),
            CompletedOrders: orders.Count(o => o.DeliveryStatus == DeliveryStatus.Delivered),
            ActiveCropListings: activeListings,
            TotalSpent: orders.Where(o => o.DeliveryStatus != DeliveryStatus.Cancelled).Sum(o => o.TotalAmount),
            RecentRequests: requests.Take(5).Select(r => r.ToDto()).ToList(),
            RecentOrders: orders.Take(5).Select(o => o.ToDto()).ToList());
    }
}
