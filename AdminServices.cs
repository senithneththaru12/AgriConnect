using System.Security.Claims;
using System.Text;
using AgriConnect.AdminService.Data;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AgriConnect.AdminService.Services;

/// <summary>Issues the JWT access tokens that every other service validates.</summary>
public sealed class JwtTokenService(IOptions<JwtOptions> options)
{
    public (string Token, DateTime ExpiresAt) CreateToken(UserAccount user)
    {
        var jwt = options.Value;
        var expires = DateTime.UtcNow.AddMinutes(jwt.ExpiryMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(AgriClaims.UserId, user.Id.ToString()),
                new Claim(AgriClaims.Name, user.FullName),
                new Claim(AgriClaims.Email, user.Email),
                new Claim(AgriClaims.Role, user.Role),
                new Claim(AgriClaims.Region, user.Region)
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)), SecurityAlgorithms.HmacSha256)
        };
        return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}

/// <summary>The Admin service owns the activity log, so it writes to its own database directly.</summary>
public sealed class LocalActivityLogger(AdminDbContext db) : IActivityLogger
{
    public async Task LogAsync(int? userId, string action, string details = "")
    {
        db.ActivityLogs.Add(new ActivityLog { ServiceName = "Admin", UserId = userId, Action = action, Details = details });
        await db.SaveChangesAsync();
    }
}

/// <summary>Creates the officer profile in the Officer service after an officer account is created here.</summary>
public sealed class OfficerServiceClient(HttpClient http) : ServiceClientBase(http, "Officer")
{
    public Task CreateOfficerProfileAsync(CreateOfficerProfileRequest request) =>
        PostAsync("api/internal/officers", request);
}

/// <summary>Reads the /api/internal/stats endpoint of another service; an outage is reported, not thrown.</summary>
public abstract class StatsClientBase(HttpClient http, string service) : ServiceClientBase(http, service)
{
    public async Task<ServiceStatsDto> GetStatsAsync()
    {
        try
        {
            return await GetAsync<ServiceStatsDto>("api/internal/stats");
        }
        catch (Exception)
        {
            return new ServiceStatsDto(ServiceName, false, []);
        }
    }
}

public sealed class FarmerStatsClient(HttpClient http) : StatsClientBase(http, "Farmer");
public sealed class SupplierStatsClient(HttpClient http) : StatsClientBase(http, "Supplier");
public sealed class OfficerStatsClient(HttpClient http) : StatsClientBase(http, "Officer");
