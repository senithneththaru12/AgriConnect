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
[Route("api/deliveries")]
[Authorize(Roles = Roles.Supplier)]
public class DeliveriesController(SupplierDbContext db, FarmerClient farmers, IActivityLogger activity) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<ActionResult<List<DeliveryDto>>> Mine()
    {
        var supplierId = User.GetUserId();
        var list = await db.Deliveries.AsNoTracking().Where(d => d.SupplierId == supplierId)
            .OrderByDescending(d => d.Id).ToListAsync();
        return list.Select(d => d.ToDto()).ToList();
    }

    /// <summary>Moves a delivery forward and pushes the new status to the farmer's order in the Farmer service.</summary>
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<DeliveryDto>> UpdateStatus(int id, UpdateDeliveryStatusRequest request)
    {
        var delivery = await db.Deliveries.FindAsync(id) ?? throw ApiException.NotFound("Delivery");
        if (delivery.SupplierId != User.GetUserId()) throw ApiException.Forbidden("This delivery belongs to another supplier.");
        if (!DeliveryRules.CanMove(delivery.Status, request.Status))
            throw ApiException.Conflict($"A delivery cannot move from {delivery.Status} to {request.Status}.");

        // Farmer service is updated first: if it is unreachable the supplier sees an error and nothing changes.
        await farmers.UpdateOrderDeliveryAsync(delivery.FarmerOrderId, request.Status);

        delivery.Status = request.Status;
        delivery.UpdatedAt = DateTime.UtcNow;
        if (request.Status == DeliveryStatus.Delivered) delivery.DeliveredAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await activity.LogAsync(delivery.SupplierId, "DeliveryStatusChanged", $"Delivery #{delivery.Id} → {delivery.Status}");
        return delivery.ToDto();
    }
}
