using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Shared.Contracts;

// ---------- Registration / profile ----------

public class FarmerRegistrationRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(6), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Phone] public string Phone { get; set; } = "";
    [Required] public string Region { get; set; } = "";
    [Required, StringLength(100)] public string FarmName { get; set; } = "";
    [Range(0.1, 10000)] public decimal LandSizeAcres { get; set; } = 1;
    [Required, StringLength(200)] public string Address { get; set; } = "";
}

public record FarmerProfileDto(
    int UserId, string FullName, string Email, string Phone, string Region,
    string FarmName, decimal LandSizeAcres, string Address);

public record FarmerSummaryDto(int UserId, string FullName, string Region, string FarmName);

// ---------- Supply requests ----------

public class CreateSupplyRequestRequest
{
    [Required, StringLength(100)] public string ItemName { get; set; } = "";
    [Required] public string Category { get; set; } = "Fertilizer";
    [Range(0.01, 1_000_000)] public decimal Quantity { get; set; } = 1;
    [Required, StringLength(20)] public string Unit { get; set; } = "kg";
    [Required, StringLength(200)] public string DeliveryLocation { get; set; } = "";
    [DataType(DataType.Date)] public DateTime PreferredDate { get; set; } = DateTime.Today.AddDays(7);
    [StringLength(500)] public string? Notes { get; set; }
}

/// <summary>
/// Supply request as seen by every party. The Farmer service sends this same contract
/// to the Supplier and Officer services when a new request is submitted.
/// </summary>
public record SupplyRequestDto(
    int Id, int FarmerId, string FarmerName, string Region,
    string ItemName, string Category, decimal Quantity, string Unit,
    string DeliveryLocation, DateTime PreferredDate, string? Notes,
    SupplyRequestStatus Status, string? OfficerName, string? OfficerComment, DateTime CreatedAt);

/// <summary>Internal: Officer service reports its decision back to the Farmer service.</summary>
public class VerificationResultRequest
{
    public bool Approved { get; set; }
    public int OfficerId { get; set; }
    public string OfficerName { get; set; } = "";
    public string? Comment { get; set; }
}

public class ConfirmOrderRequest
{
    [Range(1, int.MaxValue)] public int QuotationId { get; set; }
}

// ---------- Orders ----------

public record OrderDto(
    int Id, int SupplyRequestId, int FarmerId, int SupplierId, string SupplierName, int QuotationId,
    string ItemName, decimal Quantity, string Unit, decimal UnitPrice, decimal TotalAmount,
    DeliveryStatus DeliveryStatus, DateTime ExpectedDeliveryDate, DateTime CreatedAt);

/// <summary>Internal: Supplier service pushes delivery progress to the Farmer service.</summary>
public class UpdateOrderDeliveryRequest
{
    public DeliveryStatus Status { get; set; }
}

// ---------- Crop marketplace ----------

public class CropListingRequest
{
    [Required, StringLength(100)] public string CropName { get; set; } = "";
    [StringLength(100)] public string? Variety { get; set; }
    [Range(0.01, 1_000_000)] public decimal Quantity { get; set; } = 1;
    [Required, StringLength(20)] public string Unit { get; set; } = "kg";
    [Range(0.01, 10_000_000)] public decimal PricePerUnit { get; set; } = 1;
    [DataType(DataType.Date)] public DateTime HarvestDate { get; set; } = DateTime.Today;
    [Required, StringLength(200)] public string Location { get; set; } = "";
    [StringLength(1000)] public string? Description { get; set; }
    public bool IsAvailable { get; set; } = true;
}

public record CropListingDto(
    int Id, int FarmerId, string FarmerName, string FarmerPhone, string FarmerEmail, string Region,
    string CropName, string? Variety, decimal Quantity, string Unit, decimal PricePerUnit,
    DateTime HarvestDate, string Location, string? Description, bool IsAvailable, DateTime CreatedAt);

// ---------- Dashboard ----------

public record FarmerDashboardDto(
    int TotalRequests, int PendingRequests, int ApprovedRequests, int ActiveOrders, int CompletedOrders,
    int ActiveCropListings, decimal TotalSpent, List<SupplyRequestDto> RecentRequests, List<OrderDto> RecentOrders);
