using AgriConnect.Shared.Contracts;

namespace AgriConnect.WebClient.Models;

public class ReviewViewModel
{
    public VerificationDetailDto Detail { get; set; } = null!;
    public VerificationDecisionRequest Decision { get; set; } = new();
}

public class OfficerRecommendationsViewModel
{
    public List<RecommendationDto> Sent { get; set; } = [];
    public List<FarmerSummaryDto> Farmers { get; set; } = [];
    public RecommendationRequest Form { get; set; } = new();
}
