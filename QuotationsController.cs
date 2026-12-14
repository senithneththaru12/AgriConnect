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

/// <summary>Quotation processing: suppliers review regional requests and quote price, stock and delivery time.</summary>
[ApiController]
[Authorize(Roles = Roles.Supplier)]
public class QuotationsController(SupplierDbContext db, IActivityLogger activity) : ControllerBase
{
    /// <summary>Requests from farmers in the supplier's region that are still accepting quotations.</summary>
    [HttpGet("api/requests/open")]
    public async Task<ActionResult<List<IncomingRequestDto>>> OpenRequests()
    {
        var supplier = await GetSupplierAsync();
        var requests = await db.IncomingRequests.AsNoTracking()
            .Where(r => r.Region == supplier.Region &&
                        (r.Status == SupplyRequestStatus.Submitted || r.Status == SupplyRequestStatus.Approved))
            .OrderBy(r => r.PreferredDate).ToListAsync();
        var quotedIds = await db.Quotations
            .Where(q => q.SupplierId == supplier.UserId && q.Status != QuotationStatus.Withdrawn)
            .Select(q => q.SupplyRequestId).ToListAsync();
        var inventory = await db.Inventory.AsNoTracking().Where(i => i.SupplierId == supplier.UserId).ToListAsync();

        return requests.Select(r =>
        {
            var match = inventory.FirstOrDefault(i => i.Matches(r.ItemName));
            return new IncomingRequestDto(r.SupplyRequestId, r.FarmerName, r.Region, r.ItemName, r.Category, r.Quantity,
                r.Unit, r.DeliveryLocation, r.PreferredDate, r.Notes, r.Status, quotedIds.Contains(r.SupplyRequestId),
                match?.StockQuantity, match?.UnitPrice);
        }).ToList();
    }

    [HttpPost("api/quotations")]
    public async Task<ActionResult<QuotationDto>> Create(CreateQuotationRequest request)
    {
        var supplier = await GetSupplierAsync();
        var incoming = await db.IncomingRequests.FindAsync(request.SupplyRequestId)
                       ?? throw ApiException.NotFound("Supply request");

        if (incoming.Region != supplier.Region)
            throw ApiException.Forbidden("You can only quote for requests in your region.");
        if (!incoming.AcceptsQuotations)
            throw ApiException.Conflict($"This request is {incoming.Status} and no longer accepts quotations.");
        if (await db.Quotations.AnyAsync(q => q.SupplyRequestId == incoming.SupplyRequestId &&
                                              q.SupplierId == supplier.UserId && q.Status == QuotationStatus.Pending))
            throw ApiException.Conflict("You already have a pending quotation for this request. Withdraw it first to re-quote.");

        var stockItem = (await db.Inventory.Where(i => i.SupplierId == supplier.UserId).ToListAsync())
            .FirstOrDefault(i => i.Matches(incoming.ItemName));
        if (stockItem is not null && request.AvailableQuantity > stockItem.StockQuantity)
            throw ApiException.BadRequest(
                $"Available quantity exceeds your stock of {stockItem.ItemName} ({stockItem.StockQuantity} {stockItem.Unit}).");

        var quotation = new Quotation
        {
            Request = incoming,
            SupplyRequestId = incoming.SupplyRequestId,
            Supplier = supplier,
            SupplierId = supplier.UserId,
            UnitPrice = request.UnitPrice,
            AvailableQuantity = request.AvailableQuantity,
            EstimatedDeliveryDays = request.EstimatedDeliveryDays,
            Notes = request.Notes?.Trim()
        };
        db.Quotations.Add(quotation);
        await db.SaveChangesAsync();

        await activity.LogAsync(supplier.UserId, "QuotationSubmitted",
            $"Quotation #{quotation.Id} for request #{incoming.SupplyRequestId}: LKR {quotation.TotalPrice:N2}");
        return Created($"/api/quotations/{quotation.Id}", quotation.ToDto());
    }

    [HttpGet("api/quotations/mine")]
    public async Task<ActionResult<List<QuotationDto>>> Mine()
    {
        var supplierId = User.GetUserId();
        var list = await db.Quotations.AsNoTracking().Include(q => q.Request).Include(q => q.Supplier)
            .Where(q => q.SupplierId == supplierId).OrderByDescending(q => q.Id).ToListAsync();
        return list.Select(q => q.ToDto()).ToList();
    }

    [HttpPost("api/quotations/{id:int}/withdraw")]
    public async Task<ActionResult<QuotationDto>> Withdraw(int id)
    {
        var quotation = await db.Quotations.Include(q => q.Request).Include(q => q.Supplier).FirstOrDefaultAsync(q => q.Id == id)
                        ?? throw ApiException.NotFound("Quotation");
        if (quotation.SupplierId != User.GetUserId()) throw ApiException.Forbidden("This quotation belongs to another supplier.");
        if (quotation.Status != QuotationStatus.Pending) throw ApiException.Conflict("Only pending quotations can be withdrawn.");

        quotation.Status = QuotationStatus.Withdrawn;
        await db.SaveChangesAsync();
        return quotation.ToDto();
    }

    private async Task<Supplier> GetSupplierAsync() =>
        await db.Suppliers.FindAsync(User.GetUserId()) ?? throw ApiException.NotFound("Supplier profile");
}
