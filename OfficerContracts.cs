using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Shared.Contracts;

public record OfficerProfileDto(int UserId, string FullName, string Email, string Phone, string Region, string Designation);

/// <summary>Internal: Admin service creates the officer's profile after creating the account.</summary>
public class CreateOfficerProfileRequest
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Region { get; set; } = "";
    public string Designation { get; set; } = "";
}

// ---------- Verification workflow ----------

public record VerificationDto(
    int Id, int SupplyRequestId, int FarmerId, string FarmerName, string Region,
    string ItemName, string Category, decimal Quantity, string Unit, string DeliveryLocation,
    DateTime PreferredDate, string? Notes,
    int? OfficerId, string? OfficerName, VerificationStatus Status, List<string> ComplianceFlags,
    bool? QualityStandardsMet, bool? QuantityReasonable, bool? SupplierCompliant, string? Comments,
    DateTime ReceivedAt, DateTime? DecidedAt);

public record VerificationDetailDto(VerificationDto Verification, List<QuotationDto> Quotations);

public class VerificationDecisionRequest
{
    public bool Approved { get; set; }
    public bool QualityStandardsMet { get; set; }
    public bool QuantityReasonable { get; set; }
    public bool SupplierCompliant { get; set; }
    [Required, StringLength(1000)] public string Comments { get; set; } = "";
}

// ---------- Recommendations ----------

public class RecommendationRequest
{
    /// <summary>Target one farmer, or leave empty to send to every farmer in <see cref="Region"/>.</summary>
    public int? FarmerId { get; set; }
    public string? Region { get; set; }
    [Required] public string Category { get; set; } = "Crop Management";
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required, StringLength(2000)] public string Content { get; set; } = "";
}

public record RecommendationDto(
    int Id, int OfficerId, string OfficerName, int? FarmerId, string? FarmerName, string? Region,
    string Category, string Title, string Content, DateTime CreatedAt);

// ---------- Compliance & dashboard ----------

public record ComplianceOverviewDto(
    int Total, int Pending, int Approved, int Rejected, double ApprovalRate, double AverageReviewHours,
    int FlaggedRequests, Dictionary<string, int> FlagCounts, List<VerificationDto> FlaggedPending);

public record OfficerDashboardDto(
    int PendingCount, int ApprovedCount, int RejectedCount, int DecidedLast7Days, int RecommendationsGiven,
    List<VerificationDto> PendingQueue);
