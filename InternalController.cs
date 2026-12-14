using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Security;
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.SupplierService.Controllers;

/// <summary>Service-to-service endpoints (internal API key, not routed by the gateway).</summary>
[ApiController]
[Route("api/internal")]
[InternalApi]
public class InternalController(SupplierDbContext db) : ControllerBase
{
    /// <summary>Farmer service → new supply request; this is how regional suppliers get notified. Idempotent.</summary>
    [HttpPost("requests")]
    public async Task<IActionResult> ReceiveRequest(SupplyRequestDto request)
    {
        if (await db.IncomingRequests.FindAsync(request.Id) is null)
        {
            db.IncomingRequests.Add(request.ToIncoming());
            await db.SaveChangesAsync();
        }
        return Accepted();
    }

    /// <summary>Farmer service → request approved / rejected / cancelled.</summary>
    [HttpPut("requests/{id:int}/status")]
    public async Task<IActionResult> UpdateRequestStatus(int id, RequestStatusUpdate update)
    {
        var incoming = await db.IncomingRequests.FindAsync(id) ?? throw ApiException.NotFound("Supply request");
        incoming.Status = update.Status;

        // A closed request rejects every quotation that is still pending.
        if (update.Status is SupplyRequestStatus.Rejected or SupplyRequestStatus.Cancelled)
        {
            var pending = await db.Quotations.Where(q => q.SupplyRequestId == id && q.Status == QuotationStatus.Pending).ToListAsync();
            pending.ForEach(q => q.Status = QuotationStatus.Rejected);
        }
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Farmer and Officer services → all quotations for a request (for comparison / verification).</summary>
    [HttpGet("quotations/by-request/{requestId:int}")]
    public async Task<ActionResult<List<QuotationDto>>> ByRequest(int requestId)
    {
        var list = await db.Quotations.AsNoTracking().Include(q => q.Request).Include(q => q.Supplier)
            .Where(q => q.SupplyRequestId == requestId && q.Status != QuotationStatus.Withdrawn)
            .OrderBy(q => q.Id).ToListAsync();
        return list.Select(q => q.ToDto()).ToList();
    }

    /// <summary>
    /// Farmer service → the farmer chose this quotation. Accepts it, rejects competing quotations,
    /// reserves stock and schedules the delivery.
    /// </summary>
    [HttpPost("quotations/{id:int}/accept")]
    public async Task<ActionResult<DeliveryDto>> Accept(int id, AcceptQuotationRequest request)
    {
        var quotation = await db.Quotations.Include(q => q.Request).Include(q => q.Supplier).FirstOrDefaultAsync(q => q.Id == id)
                        ?? throw ApiException.NotFound("Quotation");
        if (quotation.Status != QuotationStatus.Pending)
            throw ApiException.Conflict("This quotation is no longer available.");
        if (!quotation.Request.AcceptsQuotations)
            throw ApiException.Conflict($"The supply request is {quotation.Request.Status}.");

        quotation.Status = QuotationStatus.Accepted;
        quotation.Request.Status = SupplyRequestStatus.Ordered;

        var competing = await db.Quotations
            .Where(q => q.SupplyRequestId == quotation.SupplyRequestId && q.Id != id && q.Status == QuotationStatus.Pending)
            .ToListAsync();
        competing.ForEach(q => q.Status = QuotationStatus.Rejected);

        var stockItem = (await db.Inventory.Where(i => i.SupplierId == quotation.SupplierId).ToListAsync())
            .FirstOrDefault(i => i.Matches(quotation.Request.ItemName));
        if (stockItem is not null)
        {
            stockItem.StockQuantity = Math.Max(0, stockItem.StockQuantity - quotation.QuotedQuantity);
            stockItem.UpdatedAt = DateTime.UtcNow;
        }

        var delivery = new Delivery
        {
            QuotationId = quotation.Id,
            SupplyRequestId = quotation.SupplyRequestId,
            FarmerOrderId = request.FarmerOrderId,
            FarmerId = request.FarmerId,
            FarmerName = quotation.Request.FarmerName,
            SupplierId = quotation.SupplierId,
            ItemName = quotation.Request.ItemName,
            Quantity = quotation.QuotedQuantity,
            Unit = quotation.Request.Unit,
            TotalAmount = quotation.TotalPrice,
            DeliveryLocation = quotation.Request.DeliveryLocation,
            ExpectedDate = DateTime.Today.AddDays(quotation.EstimatedDeliveryDays)
        };
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();
        return delivery.ToDto();
    }

    /// <summary>Admin service → analytics.</summary>
    [HttpGet("stats")]
    public async Task<ActionResult<ServiceStatsDto>> Stats()
    {
        var deliveries = await db.Deliveries.AsNoTracking().ToListAsync();
        var inventory = await db.Inventory.AsNoTracking().ToListAsync();
        return new ServiceStatsDto("Supplier", true, new Dictionary<string, decimal>
        {
            ["Suppliers"] = await db.Suppliers.CountAsync(),
            ["Quotations"] = await db.Quotations.CountAsync(),
            ["Deliveries in progress"] = deliveries.Count(d => d.Status is not (DeliveryStatus.Delivered or DeliveryStatus.Cancelled)),
            ["Deliveries completed"] = deliveries.Count(d => d.Status == DeliveryStatus.Delivered),
            ["Delivered value (LKR)"] = deliveries.Where(d => d.Status == DeliveryStatus.Delivered).Sum(d => d.TotalAmount),
            ["Low stock items"] = inventory.Count(i => i.IsLowStock)
        });
    }
}
