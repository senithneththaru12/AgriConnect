using AgriConnect.AdminService.Data;
using AgriConnect.AdminService.Services;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.AdminService.Controllers;

/// <summary>Platform monitoring: activity feed and cross-service analytics (admin dashboard).</summary>
[ApiController]
[Authorize(Roles = Roles.Admin)]
public class MonitoringController(
    AdminDbContext db, FarmerStatsClient farmerStats, SupplierStatsClient supplierStats, OfficerStatsClient officerStats)
    : ControllerBase
{
    [HttpGet("api/activity")]
    public async Task<ActionResult<List<ActivityLogDto>>> GetActivity([FromQuery] string? service, [FromQuery] int take = 100)
    {
        var query = db.ActivityLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(service)) query = query.Where(a => a.ServiceName == service);

        return await query.OrderByDescending(a => a.Id)
            .Take(Math.Clamp(take, 1, 500))
            .Select(a => new ActivityLogDto(a.Id, a.ServiceName, a.UserId, a.Action, a.Details, a.Timestamp))
            .ToListAsync();
    }

    /// <summary>Aggregates local user data with statistics pulled from every other service in parallel.</summary>
    [HttpGet("api/analytics/summary")]
    public async Task<ActionResult<PlatformAnalyticsDto>> GetSummary()
    {
        var statsTasks = new[] { farmerStats.GetStatsAsync(), supplierStats.GetStatsAsync(), officerStats.GetStatsAsync() };

        var users = await db.Users.AsNoTracking().ToListAsync();
        var since = DateTime.UtcNow.AddHours(-24);
        var activity24h = await db.ActivityLogs.CountAsync(a => a.Timestamp >= since);
        var recent = await db.ActivityLogs.AsNoTracking().OrderByDescending(a => a.Id).Take(10)
            .Select(a => new ActivityLogDto(a.Id, a.ServiceName, a.UserId, a.Action, a.Details, a.Timestamp))
            .ToListAsync();

        var services = (await Task.WhenAll(statsTasks)).ToList();
        services.Insert(0, new ServiceStatsDto("Admin", true, new Dictionary<string, decimal>
        {
            ["Accounts"] = users.Count,
            ["Logins (24h)"] = await db.ActivityLogs.CountAsync(a => a.Timestamp >= since && a.Action == "Login")
        }));

        return new PlatformAnalyticsDto(
            users.Count,
            users.Count(u => u.IsActive),
            Roles.All.ToDictionary(r => r, r => users.Count(u => u.Role == r)),
            activity24h,
            services,
            recent);
    }
}
