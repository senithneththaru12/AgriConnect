using AgriConnect.AdminService.Data;
using AgriConnect.AdminService.Services;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.AdminService.Controllers;

/// <summary>User account management for system administrators.</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController(
    AdminDbContext db, UserAccountService accounts, OfficerServiceClient officers, IActivityLogger activity) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UserDto>>> GetUsers([FromQuery] string? role, [FromQuery] string? search)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(role)) query = query.Where(u => u.Role == role);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.FullName.Contains(search) || u.Email.Contains(search));

        var users = await query.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync();
        return users.Select(u => u.ToDto()).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> GetUser(int id) =>
        (await db.Users.FindAsync(id) ?? throw ApiException.NotFound("User")).ToDto();

    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<UserDto>> UpdateStatus(int id, UpdateUserStatusRequest request)
    {
        if (id == User.GetUserId() && !request.IsActive)
            throw ApiException.BadRequest("You cannot deactivate your own account.");

        var user = await db.Users.FindAsync(id) ?? throw ApiException.NotFound("User");
        user.IsActive = request.IsActive;
        await db.SaveChangesAsync();
        await activity.LogAsync(User.GetUserId(), request.IsActive ? "UserActivated" : "UserDeactivated", user.Email);
        return user.ToDto();
    }

    /// <summary>
    /// Creates an Agriculture Officer: account here, profile in the Officer service.
    /// If the Officer service call fails the account is removed again (compensating action).
    /// </summary>
    [HttpPost("officers")]
    public async Task<ActionResult<UserDto>> CreateOfficer(CreateOfficerRequest request)
    {
        var user = await accounts.CreateAsync(new CreateUserRequest
        {
            FullName = request.FullName, Email = request.Email, Password = request.Password,
            Phone = request.Phone, Region = request.Region, Role = Roles.Officer
        });

        try
        {
            await officers.CreateOfficerProfileAsync(new CreateOfficerProfileRequest
            {
                UserId = user.Id, FullName = user.FullName, Email = user.Email,
                Phone = user.Phone, Region = user.Region, Designation = request.Designation
            });
        }
        catch
        {
            await accounts.DeleteAsync(user.Id);
            throw;
        }

        await activity.LogAsync(User.GetUserId(), "OfficerCreated", $"{user.FullName} ({user.Region})");
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user.ToDto());
    }
}
