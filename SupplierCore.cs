using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Http;
using AgriConnect.SupplierService.Data;

namespace AgriConnect.SupplierService.Services;

/// <summary>Supplier → Admin: account creation during registration.</summary>
public sealed class AdminClient(HttpClient http) : ServiceClientBase(http, "Admin")
{
    public Task<CreateUserResponse> CreateUserAsync(CreateUserRequest request) =>
        PostAsync<CreateUserRequest, CreateUserResponse>("api/internal/users", request);

    public Task DeleteUserAsync(int userId) => DeleteAsync($"api/internal/users/{userId}");
}

/// <summary>Supplier → Farmer: pushes delivery status changes to the farmer's order.</summary>
public sealed class FarmerClient(HttpClient http) : ServiceClientBase(http, "Farmer")
{
    public Task UpdateOrderDeliveryAsync(int farmerOrderId, DeliveryStatus status) =>
        PutAsync($"api/internal/orders/{farmerOrderId}/delivery", new UpdateOrderDeliveryRequest { Status = status });
}

public static class Mappings
{
    public static SupplierProfileDto ToDto(this Supplier s) =>
        new(s.UserId, s.FullName, s.Email, s.Phone, s.Region, s.CompanyName, s.BusinessRegNo, s.Address);

    public static InventoryItemDto ToDto(this InventoryItem i) =>
        new(i.Id, i.ItemName, i.Category, i.Unit, i.StockQuantity, i.UnitPrice, i.ReorderLevel, i.IsLowStock, i.UpdatedAt);

    public static void Apply(this InventoryItem i, InventoryItemRequest r)
    {
        i.ItemName = r.ItemName.Trim();
        i.Category = r.Category;
        i.Unit = r.Unit;
        i.StockQuantity = r.StockQuantity;
        i.UnitPrice = r.UnitPrice;
        i.ReorderLevel = r.ReorderLevel;
        i.UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Requires Request and Supplier to be loaded.</summary>
    public static QuotationDto ToDto(this Quotation q) =>
        new(q.Id, q.SupplyRequestId, q.SupplierId, q.Supplier.FullName, q.Supplier.CompanyName, q.Request.ItemName,
            q.UnitPrice, q.AvailableQuantity, q.Request.Quantity, q.TotalPrice, q.EstimatedDeliveryDays,
            q.Notes, q.Status, q.CreatedAt);

    public static DeliveryDto ToDto(this Delivery d) =>
        new(d.Id, d.QuotationId, d.SupplyRequestId, d.FarmerOrderId, d.FarmerName, d.ItemName, d.Quantity, d.Unit,
            d.TotalAmount, d.DeliveryLocation, d.Status, d.ExpectedDate, d.DeliveredAt, d.UpdatedAt);

    public static IncomingRequest ToIncoming(this SupplyRequestDto r) => new()
    {
        SupplyRequestId = r.Id, FarmerId = r.FarmerId, FarmerName = r.FarmerName, Region = r.Region,
        ItemName = r.ItemName, Category = r.Category, Quantity = r.Quantity, Unit = r.Unit,
        DeliveryLocation = r.DeliveryLocation, PreferredDate = r.PreferredDate, Notes = r.Notes, Status = r.Status
    };
}
