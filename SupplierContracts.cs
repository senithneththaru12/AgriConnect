using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Shared.Contracts;

// ---------- Registration / profile ----------

public class SupplierRegistrationRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(6), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Phone] public string Phone { get; set; } = "";
    [Required] public string Region { get; set; } = "";
    [Required, StringLength(150)] public string CompanyName { get; set; } = "";
    [Required, StringLength(50)] public string BusinessRegNo { get; set; } = "";
    [Required, StringLength(200)] public string Address { get; set; } = "";
}

public record SupplierProfileDto(
    int UserId, string FullName, string Email, string Phone, string Region,
    string CompanyName, string BusinessRegNo, string Address);

// ---------- Inventory ----------

public class InventoryItemRequest
{
    [Required, StringLength(100)] public string ItemName { get; set; } = "";
    [Required] public string Category { get; set; } = "Fertilizer";
    [Required, StringLength(20)] public string Unit { get; set; } = "kg";
    [Range(0, 10_000_000)] public decimal StockQuantity { get; set; }
    [Range(0.01, 10_000_000)] public decimal UnitPrice { get; set; } = 1;
    [Range(0, 10_000_000)] public decimal ReorderLevel { get; set; } = 10;
}

public record InventoryItemDto(
    int Id, string ItemName, string Category, string Unit, decimal StockQuantity,
    decimal UnitPrice, decimal ReorderLevel, bool IsLowStock, DateTime UpdatedAt);

// ---------- Incoming requests & quotations ----------

public record IncomingRequestDto(
    int SupplyRequestId, string FarmerName, string Region, string ItemName, string Category,
    decimal Quantity, string Unit, string DeliveryLocation, DateTime PreferredDate, string? Notes,
    SupplyRequestStatus Status, bool AlreadyQuoted, decimal? StockAvailable, decimal? SuggestedUnitPrice);

public class CreateQuotationRequest
{
    [Range(1, int.MaxValue)] public int SupplyRequestId { get; set; }
    [Range(0.01, 10_000_000)] public decimal UnitPrice { get; set; }
    [Range(0.01, 10_000_000)] public decimal AvailableQuantity { get; set; }
    [Range(1, 90)] public int EstimatedDeliveryDays { get; set; } = 3;
    [StringLength(500)] public string? Notes { get; set; }
}

public record QuotationDto(
    int Id, int SupplyRequestId, int SupplierId, string SupplierName, string CompanyName,
    string ItemName, decimal UnitPrice, decimal AvailableQuantity, decimal RequestedQuantity, decimal TotalPrice,
    int EstimatedDeliveryDays, string? Notes, QuotationStatus Status, DateTime CreatedAt);

/// <summary>Internal: Farmer service tells the Supplier service which quotation the farmer accepted.</summary>
public class AcceptQuotationRequest
{
    public int FarmerOrderId { get; set; }
    public int FarmerId { get; set; }
}

/// <summary>Internal: request status change pushed from Farmer/Officer services.</summary>
public class RequestStatusUpdate
{
    public SupplyRequestStatus Status { get; set; }
}

// ---------- Deliveries ----------

public record DeliveryDto(
    int Id, int QuotationId, int SupplyRequestId, int FarmerOrderId, string FarmerName,
    string ItemName, decimal Quantity, string Unit, decimal TotalAmount, string DeliveryLocation,
    DeliveryStatus Status, DateTime ExpectedDate, DateTime? DeliveredAt, DateTime UpdatedAt);

public class UpdateDeliveryStatusRequest
{
    public DeliveryStatus Status { get; set; }
}

// ---------- Dashboard ----------

public record SupplierDashboardDto(
    int OpenRequests, int QuotationsSubmitted, int QuotationsAccepted, int PendingDeliveries,
    int CompletedDeliveries, int LowStockItems, decimal Revenue,
    List<QuotationDto> RecentQuotations, List<InventoryItemDto> LowStock);
