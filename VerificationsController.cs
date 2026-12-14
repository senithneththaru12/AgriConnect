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

/// <summary>Verification workflow: officers review requests + quotations and approve or reject them.</summary>
[ApiController]
[Route("api/verifications")]
[Authorize(Roles = Roles.Officer)]
public class VerificationsController(
    OfficerDbContext db, FarmerClient farmers, SupplierClient suppliers, IActivityLogger activity) : ControllerBase
{
    /// <summary>Pending requests assigned to me, plus unassigned ones in my region.</summary>
    [HttpGet("pending")]
    public async Task<ActionResult<List<VerificationDto>>> Pending()
    {
        var officer = await GetOfficerAsync();
        var list = await db.Verifications.AsNoTracking().Include(v => v.Officer)
            .Where(v => v.Status == VerificationStatus.Pending &&
                        (v.OfficerId == officer.UserId || (v.OfficerId == null && v.Region == officer.Region)))
            .OrderBy(v => v.PreferredDate).ToListAsync();
        return list.Select(v => v.ToDto()).ToList();
    }

    [HttpGet("history")]
    public async Task<ActionResult<List<VerificationDto>>> History()
    {
        var officerId = User.GetUserId();
        var list = await db.Verifications.AsNoTracking().Include(v => v.Officer)
            .Where(v => v.OfficerId == officerId && v.Status != VerificationStatus.Pending)
            .OrderByDescending(v => v.DecidedAt).ToListAsync();
        return list.Select(v => v.ToDto()).ToList();
    }

    /// <summary>Request details together with the supplier quotations (fetched live from the Supplier service).</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VerificationDetailDto>> Get(int id)
    {
        var verification = await db.Verifications.AsNoTracking().Include(v => v.Officer).FirstOrDefaultAsync(v => v.Id == id)
                           ?? throw ApiException.NotFound("Verification");
        var quotations = await suppliers.GetQuotationsAsync(verification.SupplyRequestId);
        return new VerificationDetailDto(verification.ToDto(), quotations);
    }

    [HttpPost("{id:int}/decision")]
    public async Task<ActionResult<VerificationDto>> Decide(int id, VerificationDecisionRequest request)
    {
        var officer = await GetOfficerAsync();
        var verification = await db.Verifications.Include(v => v.Officer).FirstOrDefaultAsync(v => v.Id == id)
                           ?? throw ApiException.NotFound("Verification");

        if (verification.Status != VerificationStatus.Pending)
            throw ApiException.Conflict("This request has already been decided.");
        if (verification.OfficerId is { } assigned && assigned != officer.UserId)
            throw ApiException.Forbidden("This request is assigned to another officer.");
        if (verification.OfficerId is null && verification.Region != officer.Region)
            throw ApiException.Forbidden("This request is outside your region.");
        if (request.Approved && !(request.QualityStandardsMet && request.QuantityReasonable && request.SupplierCompliant))
            throw ApiException.BadRequest("All compliance checks must pass before a request can be approved.");

        // Tell the Farmer service first; only record the decision here if that succeeded.
        await farmers.ReportVerificationAsync(verification.SupplyRequestId, new VerificationResultRequest
        {
            Approved = request.Approved,
            OfficerId = officer.UserId,
            OfficerName = officer.FullName,
            Comment = request.Comments
        });

        verification.OfficerId = officer.UserId;
        verification.Officer = officer;
        verification.Status = request.Approved ? VerificationStatus.Approved : VerificationStatus.Rejected;
        verification.QualityStandardsMet = request.QualityStandardsMet;
        verification.QuantityReasonable = request.QuantityReasonable;
        verification.SupplierCompliant = request.SupplierCompliant;
        verification.Comments = request.Comments.Trim();
        verification.DecidedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await activity.LogAsync(officer.UserId, request.Approved ? "RequestApproved" : "RequestRejected",
            $"Supply request #{verification.SupplyRequestId} ({verification.ItemName})");
        return verification.ToDto();
    }

    private async Task<Officer> GetOfficerAsync() =>
        await db.Officers.FindAsync(User.GetUserId()) ?? throw ApiException.NotFound("Officer profile");
}
