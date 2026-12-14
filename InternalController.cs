using AgriConnect.AdminService.Data;
using AgriConnect.AdminService.Services;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.AdminService.Controllers;

/// <summary>Service-to-service endpoints (protected by the internal API key, not exposed by the gateway).</summary>
[ApiController]
[Route("api/internal")]
[InternalApi]
public class InternalController(AdminDbContext db, UserAccountService accounts) : ControllerBase
{
    /// <summary>Called by the Farmer and Supplier services during self-registration.</summary>
    [HttpPost("users")]
    public async Task<ActionResult<CreateUserResponse>> CreateUser(CreateUserRequest request)
    {
        var user = await accounts.CreateAsync(request);
        db.ActivityLogs.Add(new ActivityLog
        {
            ServiceName = "Admin", UserId = user.Id, Action = "UserRegistered",
            Details = $"{user.Role} {user.Email} ({user.Region})"
        });
        await db.SaveChangesAsync();
        return new CreateUserResponse(user.Id);
    }

    /// <summary>Compensating action: removes an account when profile creation failed in another service.</summary>
    [HttpDelete("users/{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        await accounts.DeleteAsync(id);
        return NoContent();
    }

    [HttpPost("activity")]
    public async Task<IActionResult> LogActivity(ActivityLogRequest request)
    {
        db.ActivityLogs.Add(new ActivityLog
        {
            ServiceName = request.ServiceName, UserId = request.UserId,
            Action = request.Action, Details = request.Details
        });
        await db.SaveChangesAsync();
        return Accepted();
    }
}
