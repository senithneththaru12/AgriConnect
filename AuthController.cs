using AgriConnect.AdminService.Data;
using AgriConnect.AdminService.Services;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.AdminService.Controllers;

/// <summary>Central authentication for every role. Returns a JWT used to call all services.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController(
    AdminDbContext db, IPasswordHasher<UserAccount> hasher, JwtTokenService tokens, IActivityLogger activity) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            throw new ApiException(401, "Invalid email or password.");
        if (!user.IsActive)
            throw ApiException.Forbidden("This account has been deactivated by an administrator.");

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await activity.LogAsync(user.Id, "Login", $"{user.Role} {user.Email} signed in");

        var (token, expires) = tokens.CreateToken(user);
        return new LoginResponse(token, user.Id, user.FullName, user.Email, user.Role, user.Region, expires);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await db.Users.FindAsync(User.GetUserId()) ?? throw ApiException.NotFound("User");
        return user.ToDto();
    }
}
