using AgriConnect.FarmerService.Clients;
using AgriConnect.FarmerService.Data;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.FarmerService.Services;

/// <summary>
/// Orchestrates the supply request workflow that spans three services:
/// Farmer (owner of the request) → Officer (verification) + Supplier (quotations) → Farmer (order).
/// Each cross-service step has a compensating action so the services stay consistent (saga pattern).
/// </summary>
public sealed class SupplyRequestWorkflow(
    FarmerDbContext db, SupplierClient suppliers, OfficerClient officers,
    IActivityLogger activity, ILogger<SupplyRequestWorkflow> logger)
{
    public async Task<SupplyRequestDto> SubmitAsync(int farmerId, CreateSupplyRequestRequest request)
    {
        var farmer = await db.Farmers.FindAsync(farmerId) ?? throw ApiException.NotFound("Farmer profile");
        if (request.PreferredDate.Date < DateTime.Today)
            throw ApiException.BadRequest("The preferred delivery date cannot be in the past.");
        if (!Lookups.SupplyCategories.Contains(request.Category))
            throw ApiException.BadRequest($"Unknown category '{request.Category}'.");

        var entity = new SupplyRequest
        {
            Farmer = farmer,
            FarmerId = farmerId,
            ItemName = request.ItemName.Trim(),
            Category = request.Category,
            Quantity = request.Quantity,
            Unit = request.Unit,
            DeliveryLocation = request.DeliveryLocation.Trim(),
            PreferredDate = request.PreferredDate.Date,
            Notes = request.Notes?.Trim()
        };
        db.SupplyRequests.Add(entity);
        await db.SaveChangesAsync();
        var dto = entity.ToDto();

        // Step 1: send to the regional agriculture officer for verification.
        try
        {
            await officers.SubmitForVerificationAsync(dto);
        }
        catch
        {
            await RemoveAsync(entity);
            throw;
        }

        // Step 2: notify suppliers in the region so they can quote.
        try
        {
            await suppliers.PublishRequestAsync(dto);
        }
        catch
        {
            await BestEffortAsync(() => officers.WithdrawAsync(entity.Id), "withdraw verification");
            await RemoveAsync(entity);
            throw;
        }

        await activity.LogAsync(farmerId, "SupplyRequestSubmitted",
            $"Request #{entity.Id}: {entity.Quantity} {entity.Unit} of {entity.ItemName}");
        return dto;
    }

    public async Task<List<QuotationDto>> GetQuotationsAsync(int farmerId, int requestId)
    {
        await GetOwnedAsync(farmerId, requestId);
        var quotations = await suppliers.GetQuotationsAsync(requestId);
        return quotations.OrderBy(q => q.TotalPrice).ThenBy(q => q.EstimatedDeliveryDays).ToList();
    }

    public async Task<OrderDto> ConfirmOrderAsync(int farmerId, int requestId, int quotationId)
    {
        var request = await GetOwnedAsync(farmerId, requestId);
        if (request.Status != SupplyRequestStatus.Approved)
            throw ApiException.Conflict("Only requests approved by an agriculture officer can be ordered.");

        var quotations = await suppliers.GetQuotationsAsync(requestId);
        var quotation = quotations.FirstOrDefault(q => q.Id == quotationId) ?? throw ApiException.NotFound("Quotation");
        if (quotation.Status != QuotationStatus.Pending)
            throw ApiException.Conflict("This quotation is no longer available.");

        var order = new Order
        {
            SupplyRequestId = request.Id,
            FarmerId = farmerId,
            SupplierId = quotation.SupplierId,
            SupplierName = quotation.CompanyName,
            QuotationId = quotation.Id,
            ItemName = request.ItemName,
            Quantity = Math.Min(request.Quantity, quotation.AvailableQuantity),
            Unit = request.Unit,
            UnitPrice = quotation.UnitPrice,
            TotalAmount = quotation.TotalPrice,
            ExpectedDeliveryDate = DateTime.Today.AddDays(quotation.EstimatedDeliveryDays)
        };
        db.Orders.Add(order);
        request.Status = SupplyRequestStatus.Ordered;
        request.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        try
        {
            var delivery = await suppliers.AcceptQuotationAsync(quotation.Id,
                new AcceptQuotationRequest { FarmerOrderId = order.Id, FarmerId = farmerId });
            order.ExpectedDeliveryDate = delivery.ExpectedDate;
            await db.SaveChangesAsync();
        }
        catch
        {
            // Compensate: undo the local order so the farmer can try again / pick another quotation.
            db.Orders.Remove(order);
            request.Status = SupplyRequestStatus.Approved;
            await db.SaveChangesAsync();
            throw;
        }

        await activity.LogAsync(farmerId, "OrderConfirmed",
            $"Order #{order.Id} with {order.SupplierName}, total LKR {order.TotalAmount:N2}");
        return order.ToDto();
    }

    public async Task<SupplyRequestDto> CancelAsync(int farmerId, int requestId)
    {
        var request = await GetOwnedAsync(farmerId, requestId);
        if (request.Status is not (SupplyRequestStatus.Submitted or SupplyRequestStatus.Approved))
            throw ApiException.Conflict($"A request that is {request.Status} cannot be cancelled.");

        request.Status = SupplyRequestStatus.Cancelled;
        request.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await BestEffortAsync(() => officers.WithdrawAsync(requestId), "withdraw verification");
        await BestEffortAsync(() => suppliers.UpdateRequestStatusAsync(requestId, SupplyRequestStatus.Cancelled), "close supplier request");
        await activity.LogAsync(farmerId, "SupplyRequestCancelled", $"Request #{requestId}");
        return request.ToDto();
    }

    /// <summary>Officer service reports its decision.</summary>
    public async Task ApplyVerificationAsync(int requestId, VerificationResultRequest result)
    {
        var request = await db.SupplyRequests.Include(r => r.Farmer).FirstOrDefaultAsync(r => r.Id == requestId)
                      ?? throw ApiException.NotFound("Supply request");
        if (request.Status != SupplyRequestStatus.Submitted)
            throw ApiException.Conflict($"Request #{requestId} is {request.Status} and can no longer be verified.");

        request.Status = result.Approved ? SupplyRequestStatus.Approved : SupplyRequestStatus.Rejected;
        request.OfficerId = result.OfficerId;
        request.OfficerName = result.OfficerName;
        request.OfficerComment = result.Comment;
        request.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await BestEffortAsync(() => suppliers.UpdateRequestStatusAsync(requestId, request.Status), "update supplier request status");
    }

    /// <summary>Supplier service reports delivery progress.</summary>
    public async Task ApplyDeliveryUpdateAsync(int orderId, DeliveryStatus status)
    {
        var order = await db.Orders.FindAsync(orderId) ?? throw ApiException.NotFound("Order");
        order.DeliveryStatus = status;

        if (status == DeliveryStatus.Delivered)
        {
            var request = await db.SupplyRequests.FindAsync(order.SupplyRequestId);
            if (request is not null)
            {
                request.Status = SupplyRequestStatus.Completed;
                request.UpdatedAt = DateTime.UtcNow;
            }
        }
        await db.SaveChangesAsync();
    }

    private async Task<SupplyRequest> GetOwnedAsync(int farmerId, int requestId)
    {
        var request = await db.SupplyRequests.Include(r => r.Farmer).FirstOrDefaultAsync(r => r.Id == requestId)
                      ?? throw ApiException.NotFound("Supply request");
        if (request.FarmerId != farmerId) throw ApiException.Forbidden("This supply request belongs to another farmer.");
        return request;
    }

    private async Task RemoveAsync(SupplyRequest entity)
    {
        db.SupplyRequests.Remove(entity);
        await db.SaveChangesAsync();
    }

    private async Task BestEffortAsync(Func<Task> action, string description)
    {
        try { await action(); }
        catch (Exception ex) { logger.LogWarning(ex, "Could not {Description}", description); }
    }
}
