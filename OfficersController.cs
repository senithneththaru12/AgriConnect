using AgriConnect.OfficerService.Data;
using AgriConnect.OfficerService.Services;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.OfficerService.Controllers;

[ApiController]
[Authorize(Roles = Roles.Officer)]
public class OfficersController(OfficerDbContext db, FarmerClient farmers) : ControllerBase
{
    [HttpGet("api/officers/me")]
    public async Task<ActionResult<OfficerProfileDto>> Me() => (await GetOfficerAsync()).ToDto();

    [HttpGet("api/officers/dashboard")]
    public async Task<ActionResult<OfficerDashboardDto>> Dashboard()
    {
        var officer = await GetOfficerAsync();
        var mine = await db.Verifications.AsNoTracking().Include(v => v.Officer)
            .Where(v => v.OfficerId == officer.UserId || (v.OfficerId == null && v.Region == officer.Region))
            .ToListAsync();
        var weekAgo = DateTime.UtcNow.AddDays(-7);

        return new OfficerDashboardDto(
            PendingCount: mine.Count(v => v.Status == VerificationStatus.Pending),
            ApprovedCount: mine.Count(v => v.Status == VerificationStatus.Approved),
            RejectedCount: mine.Count(v => v.Status == VerificationStatus.Rejected),
            DecidedLast7Days: mine.Count(v => v.DecidedAt >= weekAgo),
            RecommendationsGiven: await db.Recommendations.CountAsync(r => r.OfficerId == officer.UserId),
            PendingQueue: mine.Where(v => v.Status == VerificationStatus.Pending)
                .OrderBy(v => v.PreferredDate).Take(10).Select(v => v.ToDto()).ToList());
    }

    /// <summary>Compliance monitoring across the officer's region.</summary>
    [HttpGet("api/compliance/overview")]
    public async Task<ActionResult<ComplianceOverviewDto>> Compliance()
    {
        var officer = await GetOfficerAsync();
        var all = await db.Verifications.AsNoTracking().Include(v => v.Officer)
            .Where(v => v.Region == officer.Region).ToListAsync();
        var decided = all.Where(v => v.DecidedAt is not null).ToList();
        var approved = all.Count(v => v.Status == VerificationStatus.Approved);
        var flagged = all.Where(v => v.FlagList.Count > 0).ToList();

        return new ComplianceOverviewDto(
            Total: all.Count,
            Pending: all.Count(v => v.Status == VerificationStatus.Pending),
            Approved: approved,
            Rejected: all.Count(v => v.Status == VerificationStatus.Rejected),
            ApprovalRate: decided.Count == 0 ? 0 : Math.Round(100.0 * approved / decided.Count, 1),
            AverageReviewHours: decided.Count == 0 ? 0
                : Math.Round(decided.Average(v => (v.DecidedAt!.Value - v.ReceivedAt).TotalHours), 1),
            FlaggedRequests: flagged.Count,
            FlagCounts: flagged.SelectMany(v => v.FlagList).GroupBy(f => f).ToDictionary(g => g.Key, g => g.Count()),
            FlaggedPending: flagged.Where(v => v.Status == VerificationStatus.Pending).Select(v => v.ToDto()).ToList());
    }

    /// <summary>Farmers in the officer's region (from the Farmer service) - used to target recommendations.</summary>
    [HttpGet("api/officers/farmers")]
    public async Task<ActionResult<List<FarmerSummaryDto>>> Farmers() =>
        await farmers.GetFarmersAsync((await GetOfficerAsync()).Region);

    private async Task<Officer> GetOfficerAsync() =>
        await db.Officers.FindAsync(User.GetUserId()) ?? throw ApiException.NotFound("Officer profile");
}

/// <summary>Expert recommendations from officers to individual farmers or a whole region.</summary>
[ApiController]
[Route("api/recommendations")]
public class RecommendationsController(OfficerDbContext db, FarmerClient farmers, IActivityLogger activity) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Officer)]
    public async Task<ActionResult<RecommendationDto>> Create(RecommendationRequest request)
    {
        var officer = await db.Officers.FindAsync(User.GetUserId()) ?? throw ApiException.NotFound("Officer profile");
        var recommendation = new Recommendation
        {
            OfficerId = officer.UserId,
            OfficerName = officer.FullName,
            Category = request.Category,
            Title = request.Title.Trim(),
            Content = request.Content.Trim(),
            Region = string.IsNullOrWhiteSpace(request.Region) ? officer.Region : request.Region
        };

        if (request.FarmerId is { } farmerId)
        {
            var farmer = await farmers.GetFarmerAsync(farmerId);
            recommendation.FarmerId = farmer.UserId;
            recommendation.FarmerName = farmer.FullName;
            recommendation.Region = farmer.Region;
        }

        db.Recommendations.Add(recommendation);
        await db.SaveChangesAsync();
        await activity.LogAsync(officer.UserId, "RecommendationIssued",
            $"{recommendation.Title} → {recommendation.FarmerName ?? recommendation.Region}");
        return Created($"/api/recommendations/{recommendation.Id}", recommendation.ToDto());
    }

    [HttpGet("mine")]
    [Authorize(Roles = Roles.Officer)]
    public async Task<ActionResult<List<RecommendationDto>>> Mine()
    {
        var officerId = User.GetUserId();
        return (await db.Recommendations.AsNoTracking().Where(r => r.OfficerId == officerId)
            .OrderByDescending(r => r.Id).ToListAsync()).Select(r => r.ToDto()).ToList();
    }

    /// <summary>Recommendations addressed to the signed-in farmer or broadcast to their region.</summary>
    [HttpGet("for-me")]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<ActionResult<List<RecommendationDto>>> ForMe()
    {
        var farmerId = User.GetUserId();
        var region = User.GetRegion();
        return (await db.Recommendations.AsNoTracking()
            .Where(r => r.FarmerId == farmerId || (r.FarmerId == null && r.Region == region))
            .OrderByDescending(r => r.Id).ToListAsync()).Select(r => r.ToDto()).ToList();
    }
}
