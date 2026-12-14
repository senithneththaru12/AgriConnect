using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Security;
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.SupplierService.Controllers;

[ApiController]
[Route("api/suppliers")]
public class SuppliersController(SupplierDbContext db, AdminClient admin, IActivityLogger activity) : ControllerBase
{
    /// <summary>Supplier self-registration (account in Admin service + profile here, with compensation).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<SupplierProfileDto>> Register(SupplierRegistrationRequest request)
    {
        var account = await admin.CreateUserAsync(new CreateUserRequest
        {
            FullName = request.FullName, Email = request.Email, Password = request.Password,
            Phone = request.Phone, Region = request.Region, Role = Roles.Supplier
        });

        var supplier = new Supplier
        {
            UserId = account.UserId,
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Phone = request.Phone.Trim(),
            Region = request.Region,
            CompanyName = request.CompanyName.Trim(),
            BusinessRegNo = request.BusinessRegNo.Trim(),
            Address = request.Address.Trim()
        };
        try
        {
            db.Suppliers.Add(supplier);
            await db.SaveChangesAsync();
        }
        catch
        {
            await admin.DeleteUserAsync(account.UserId);
            throw;
        }

        await activity.LogAsync(supplier.UserId, "SupplierRegistered", $"{supplier.CompanyName}, {supplier.Region}");
        return CreatedAtAction(nameof(Me), supplier.ToDto());
    }

    [HttpGet("me")]
    [Authorize(Roles = Roles.Supplier)]
    public async Task<ActionResult<SupplierProfileDto>> Me() =>
        (await db.Suppliers.FindAsync(User.GetUserId()) ?? throw ApiException.NotFound("Supplier profile")).ToDto();

    [HttpGet("dashboard")]
    [Authorize(Roles = Roles.Supplier)]
    public async Task<ActionResult<SupplierDashboardDto>> Dashboard()
    {
        var supplierId = User.GetUserId();
        var supplier = await db.Suppliers.FindAsync(supplierId) ?? throw ApiException.NotFound("Supplier profile");

        var openRequests = await db.IncomingRequests.CountAsync(r =>
            r.Region == supplier.Region &&
            (r.Status == SupplyRequestStatus.Submitted || r.Status == SupplyRequestStatus.Approved));
        var quotations = await db.Quotations.AsNoTracking().Include(q => q.Request).Include(q => q.Supplier)
            .Where(q => q.SupplierId == supplierId).OrderByDescending(q => q.Id).ToListAsync();
        var deliveries = await db.Deliveries.AsNoTracking().Where(d => d.SupplierId == supplierId).ToListAsync();
        var inventory = await db.Inventory.AsNoTracking().Where(i => i.SupplierId == supplierId).ToListAsync();
        var lowStock = inventory.Where(i => i.IsLowStock).ToList();

        return new SupplierDashboardDto(
            OpenRequests: openRequests,
            QuotationsSubmitted: quotations.Count,
            QuotationsAccepted: quotations.Count(q => q.Status == QuotationStatus.Accepted),
            PendingDeliveries: deliveries.Count(d => d.Status is not (DeliveryStatus.Delivered or DeliveryStatus.Cancelled)),
            CompletedDeliveries: deliveries.Count(d => d.Status == DeliveryStatus.Delivered),
            LowStockItems: lowStock.Count,
            Revenue: deliveries.Where(d => d.Status == DeliveryStatus.Delivered).Sum(d => d.TotalAmount),
            RecentQuotations: quotations.Take(5).Select(q => q.ToDto()).ToList(),
            LowStock: lowStock.Select(i => i.ToDto()).ToList());
    }
}
