using AgriConnect.OfficerService.Data;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Http;

namespace AgriConnect.OfficerService.Services;

/// <summary>Officer → Farmer: reports decisions and reads farmer data.</summary>
public sealed class FarmerClient(HttpClient http) : ServiceClientBase(http, "Farmer")
{
    public Task ReportVerificationAsync(int supplyRequestId, VerificationResultRequest result) =>
        PutAsync($"api/internal/supply-requests/{supplyRequestId}/verification", result);

    public Task<List<FarmerSummaryDto>> GetFarmersAsync(string? region) =>
        GetAsync<List<FarmerSummaryDto>>($"api/internal/farmers?region={Uri.EscapeDataString(region ?? "")}");

    public Task<FarmerProfileDto> GetFarmerAsync(int farmerId) =>
        GetAsync<FarmerProfileDto>($"api/internal/farmers/{farmerId}");
}

/// <summary>Officer → Supplier: reads the quotations attached to a request under review.</summary>
public sealed class SupplierClient(HttpClient http) : ServiceClientBase(http, "Supplier")
{
    public Task<List<QuotationDto>> GetQuotationsAsync(int supplyRequestId) =>
        GetAsync<List<QuotationDto>>($"api/internal/quotations/by-request/{supplyRequestId}");
}

/// <summary>
/// Automatic compliance screening applied when a request arrives, so officers can
/// prioritise risky requests. Rules are deliberately simple and easy to extend.
/// </summary>
public static class ComplianceRules
{
    private static readonly string[] RestrictedSubstances = ["paraquat", "carbofuran", "glyphosate", "methyl parathion", "chlorpyrifos"];

    public static List<string> Evaluate(SupplyRequestDto request)
    {
        var flags = new List<string>();
        var item = request.ItemName.ToLowerInvariant();

        if (RestrictedSubstances.Any(item.Contains))
            flags.Add("Restricted substance");
        if (request.Category == "Pesticide")
            flags.Add("Pesticide - verify registration");
        if (IsLargeQuantity(request.Quantity, request.Unit))
            flags.Add("Unusually large quantity");
        if (request.PreferredDate.Date <= DateTime.Today.AddDays(2))
            flags.Add("Urgent delivery");

        return flags;
    }

    private static bool IsLargeQuantity(decimal quantity, string unit) => unit switch
    {
        "kg" or "L" => quantity > 2000,
        "g" => quantity > 2_000_000,
        "bags" => quantity > 100,
        _ => quantity > 200
    };
}

public static class Mappings
{
    public static OfficerProfileDto ToDto(this Officer o) =>
        new(o.UserId, o.FullName, o.Email, o.Phone, o.Region, o.Designation);

    public static VerificationDto ToDto(this Verification v) =>
        new(v.Id, v.SupplyRequestId, v.FarmerId, v.FarmerName, v.Region, v.ItemName, v.Category, v.Quantity, v.Unit,
            v.DeliveryLocation, v.PreferredDate, v.Notes, v.OfficerId, v.Officer?.FullName, v.Status, v.FlagList,
            v.QualityStandardsMet, v.QuantityReasonable, v.SupplierCompliant, v.Comments, v.ReceivedAt, v.DecidedAt);

    public static RecommendationDto ToDto(this Recommendation r) =>
        new(r.Id, r.OfficerId, r.OfficerName, r.FarmerId, r.FarmerName, r.Region, r.Category, r.Title, r.Content, r.CreatedAt);
}
