using AgriConnect.FarmerService.Data;
using AgriConnect.FarmerService.Services;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.FarmerService.Controllers;

/// <summary>Service-to-service endpoints (internal API key, not routed by the gateway).</summary>
[ApiController]
[Route("api/internal")]
[InternalApi]
public class InternalController(FarmerDbContext db, SupplyRequestWorkflow workflow) : ControllerBase
{
    /// <summary>Officer service → decision on a supply request.</summary>
    [HttpPut("supply-requests/{id:int}/verification")]
    public async Task<IActionResult> ApplyVerification(int id, VerificationResultRequest request)
    {
        await workflow.ApplyVerificationAsync(id, request);
        return NoContent();
    }

    /// <summary>Supplier service → delivery progress for an order.</summary>
    [HttpPut("orders/{id:int}/delivery")]
    public async Task<IActionResult> ApplyDelivery(int id, UpdateOrderDeliveryRequest request)
    {
        await workflow.ApplyDeliveryUpdateAsync(id, request.Status);
        return NoContent();
    }

    /// <summary>Officer service → list farmers (e.g. to target recommendations).</summary>
    [HttpGet("farmers")]
    public async Task<ActionResult<List<FarmerSummaryDto>>> Farmers([FromQuery] string? region)
    {
        var query = db.Farmers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(region)) query = query.Where(f => f.Region == region);
        return await query.OrderBy(f => f.FullName)
            .Select(f => new FarmerSummaryDto(f.UserId, f.FullName, f.Region, f.FarmName)).ToListAsync();
    }

    [HttpGet("farmers/{id:int}")]
    public async Task<ActionResult<FarmerProfileDto>> Farmer(int id) =>
        (await db.Farmers.FindAsync(id) ?? throw ApiException.NotFound("Farmer")).ToDto();

    /// <summary>Admin service → analytics.</summary>
    [HttpGet("stats")]
    public async Task<ActionResult<ServiceStatsDto>> Stats()
    {
        var statuses = await db.SupplyRequests.Select(r => r.Status).ToListAsync();
        var orderTotals = await db.Orders.Where(o => o.DeliveryStatus != DeliveryStatus.Cancelled)
            .Select(o => o.TotalAmount).ToListAsync();

        return new ServiceStatsDto("Farmer", true, new Dictionary<string, decimal>
        {
            ["Farmers"] = await db.Farmers.CountAsync(),
            ["Supply requests"] = statuses.Count,
            ["Awaiting verification"] = statuses.Count(s => s == SupplyRequestStatus.Submitted),
            ["Orders"] = orderTotals.Count,
            ["Order value (LKR)"] = orderTotals.Sum(),
            ["Active crop listings"] = await db.CropListings.CountAsync(c => c.IsAvailable)
        });
    }
}
