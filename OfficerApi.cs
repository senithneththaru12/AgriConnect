using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Http;

namespace AgriConnect.WebClient.Services;

// Agriculture Officer role: consumes the Officer service through the API Gateway.

public sealed class OfficerApi(HttpClient http) : ServiceClientBase(http, "Officer")
{
    public Task<OfficerProfileDto> GetProfileAsync() => GetAsync<OfficerProfileDto>("api/officers/me");
    public Task<OfficerDashboardDto> GetDashboardAsync() => GetAsync<OfficerDashboardDto>("api/officers/dashboard");
    public Task<List<VerificationDto>> GetPendingAsync() => GetAsync<List<VerificationDto>>("api/verifications/pending");
    public Task<List<VerificationDto>> GetHistoryAsync() => GetAsync<List<VerificationDto>>("api/verifications/history");
    public Task<VerificationDetailDto> GetVerificationAsync(int id) => GetAsync<VerificationDetailDto>($"api/verifications/{id}");
    public Task<VerificationDto> DecideAsync(int id, VerificationDecisionRequest r) =>
        PostAsync<VerificationDecisionRequest, VerificationDto>($"api/verifications/{id}/decision", r);
    public Task<ComplianceOverviewDto> GetComplianceAsync() => GetAsync<ComplianceOverviewDto>("api/compliance/overview");
    public Task<List<FarmerSummaryDto>> GetFarmersAsync() => GetAsync<List<FarmerSummaryDto>>("api/officers/farmers");
    public Task<RecommendationDto> CreateRecommendationAsync(RecommendationRequest r) =>
        PostAsync<RecommendationRequest, RecommendationDto>("api/recommendations", r);
    public Task<List<RecommendationDto>> GetMyRecommendationsAsync() => GetAsync<List<RecommendationDto>>("api/recommendations/mine");
    public Task<List<RecommendationDto>> GetRecommendationsForFarmerAsync() => GetAsync<List<RecommendationDto>>("api/recommendations/for-me");
}
