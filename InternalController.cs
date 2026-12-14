using AgriConnect.OfficerService.Data;
using AgriConnect.OfficerService.Services;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.OfficerService.Controllers;

/// <summary>Service-to-service endpoints (internal API key, not routed by the gateway).</summary>
[ApiController]
[Route("api/internal")]
[InternalApi]
public class InternalController(OfficerDbContext db) : ControllerBase
{
    /// <summary>Admin service → profile for a newly created officer account.</summary>
    [HttpPost("officers")]
    public async Task<IActionResult> CreateOfficer(CreateOfficerProfileRequest request)
    {
        if (await db.Officers.FindAsync(request.UserId) is null)
        {
            db.Officers.Add(new Officer
            {
                UserId = request.UserId, FullName = request.FullName, Email = request.Email,
                Phone = request.Phone, Region = request.Region, Designation = request.Designation
            });
            await db.SaveChangesAsync();
        }
        return NoContent();
    }

    /// <summary>
    /// Farmer service → new supply request to verify. Runs the automatic compliance rules and assigns
    /// the regional officer with the smallest pending queue. Idempotent.
    /// </summary>
    [HttpPost("verifications")]
    public async Task<IActionResult> Receive(SupplyRequestDto request)
    {
        if (await db.Verifications.AnyAsync(v => v.SupplyRequestId == request.Id)) return Accepted();

        var regionalOfficers = await db.Officers.Where(o => o.Region == request.Region).Select(o => o.UserId).ToListAsync();
        int? assignedOfficer = null;
        if (regionalOfficers.Count > 0)
        {
            var pendingCounts = await db.Verifications
                .Where(v => v.Status == VerificationStatus.Pending && v.OfficerId != null && regionalOfficers.Contains(v.OfficerId.Value))
                .GroupBy(v => v.OfficerId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            assignedOfficer = regionalOfficers
                .OrderBy(id => pendingCounts.FirstOrDefault(p => p.Key == id)?.Count ?? 0).First();
        }

        db.Verifications.Add(new Verification
        {
            SupplyRequestId = request.Id,
            FarmerId = request.FarmerId,
            FarmerName = request.FarmerName,
            Region = request.Region,
            ItemName = request.ItemName,
            Category = request.Category,
            Quantity = request.Quantity,
            Unit = request.Unit,
            DeliveryLocation = request.DeliveryLocation,
            PreferredDate = request.PreferredDate,
            Notes = request.Notes,
            OfficerId = assignedOfficer,
            ComplianceFlags = string.Join(';', ComplianceRules.Evaluate(request))
        });
        await db.SaveChangesAsync();
        return Accepted();
    }

    /// <summary>Farmer service → request cancelled (or compensation after a failed submission).</summary>
    [HttpDelete("verifications/by-request/{supplyRequestId:int}")]
    public async Task<IActionResult> Withdraw(int supplyRequestId)
    {
        var verification = await db.Verifications.FirstOrDefaultAsync(v => v.SupplyRequestId == supplyRequestId);
        if (verification is { Status: VerificationStatus.Pending })
        {
            db.Verifications.Remove(verification);
            await db.SaveChangesAsync();
        }
        return NoContent();
    }

    /// <summary>Admin service → analytics.</summary>
    [HttpGet("stats")]
    public async Task<ActionResult<ServiceStatsDto>> Stats()
    {
        var statuses = await db.Verifications.Select(v => v.Status).ToListAsync();
        return new ServiceStatsDto("Officer", true, new Dictionary<string, decimal>
        {
            ["Officers"] = await db.Officers.CountAsync(),
            ["Pending verifications"] = statuses.Count(s => s == VerificationStatus.Pending),
            ["Approved"] = statuses.Count(s => s == VerificationStatus.Approved),
            ["Rejected"] = statuses.Count(s => s == VerificationStatus.Rejected),
            ["Recommendations"] = await db.Recommendations.CountAsync()
        });
    }
}
