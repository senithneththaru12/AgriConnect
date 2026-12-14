using AgriConnect.FarmerService.Data;
using AgriConnect.FarmerService.Services;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.FarmerService.Controllers;

[ApiController]
[Route("api/supply-requests")]
[Authorize]
public class SupplyRequestsController(FarmerDbContext db, SupplyRequestWorkflow workflow) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<ActionResult<SupplyRequestDto>> Create(CreateSupplyRequestRequest request)
    {
        var dto = await workflow.SubmitAsync(User.GetUserId(), request);
        return CreatedAtAction(nameof(Get), new { id = dto.Id }, dto);
    }

    [HttpGet("mine")]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<ActionResult<List<SupplyRequestDto>>> Mine([FromQuery] SupplyRequestStatus? status)
    {
        var farmerId = User.GetUserId();
        var query = db.SupplyRequests.AsNoTracking().Include(r => r.Farmer).Where(r => r.FarmerId == farmerId);
        if (status is not null) query = query.Where(r => r.Status == status);
        var list = await query.OrderByDescending(r => r.Id).ToListAsync();
        return list.Select(r => r.ToDto()).ToList();
    }

    /// <summary>Farmers can read their own requests; officers, suppliers and admins can read any.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupplyRequestDto>> Get(int id)
    {
        var request = await db.SupplyRequests.AsNoTracking().Include(r => r.Farmer).FirstOrDefaultAsync(r => r.Id == id)
                      ?? throw ApiException.NotFound("Supply request");
        if (User.IsInRole(Roles.Farmer) && request.FarmerId != User.GetUserId())
            throw ApiException.Forbidden("This supply request belongs to another farmer.");
        return request.ToDto();
    }

    /// <summary>Compare the quotations suppliers have submitted (cheapest first).</summary>
    [HttpGet("{id:int}/quotations")]
    [Authorize(Roles = Roles.Farmer)]
    public Task<List<QuotationDto>> Quotations(int id) => workflow.GetQuotationsAsync(User.GetUserId(), id);

    /// <summary>Select a supplier's quotation and confirm the order (request must be officer-approved).</summary>
    [HttpPost("{id:int}/confirm")]
    [Authorize(Roles = Roles.Farmer)]
    public Task<OrderDto> Confirm(int id, ConfirmOrderRequest request) =>
        workflow.ConfirmOrderAsync(User.GetUserId(), id, request.QuotationId);

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Roles.Farmer)]
    public Task<SupplyRequestDto> Cancel(int id) => workflow.CancelAsync(User.GetUserId(), id);
}

[ApiController]
[Route("api/orders")]
[Authorize(Roles = Roles.Farmer)]
public class OrdersController(FarmerDbContext db) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<ActionResult<List<OrderDto>>> Mine()
    {
        var farmerId = User.GetUserId();
        var orders = await db.Orders.AsNoTracking().Where(o => o.FarmerId == farmerId).OrderByDescending(o => o.Id).ToListAsync();
        return orders.Select(o => o.ToDto()).ToList();
    }
}
