using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Shared.Contracts;

// ---------- Authentication ----------

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public record LoginResponse(
    string Token, int UserId, string FullName, string Email, string Role, string Region, DateTime ExpiresAt);

/// <summary>Internal call used by Farmer/Supplier/Admin services to create a platform account.</summary>
public class CreateUserRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(6)] public string Password { get; set; } = "";
    [Required, Phone] public string Phone { get; set; } = "";
    [Required] public string Role { get; set; } = "";
    [Required] public string Region { get; set; } = "";
}

public record CreateUserResponse(int UserId);

// ---------- User management ----------

public record UserDto(
    int Id, string FullName, string Email, string Phone, string Role, string Region, bool IsActive, DateTime CreatedAt);

public class UpdateUserStatusRequest
{
    public bool IsActive { get; set; }
}

public class CreateOfficerRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(6)] public string Password { get; set; } = "";
    [Required, Phone] public string Phone { get; set; } = "";
    [Required] public string Region { get; set; } = "";
    [Required, StringLength(100)] public string Designation { get; set; } = "Agriculture Instructor";
}

// ---------- Activity monitoring ----------

public class ActivityLogRequest
{
    [Required] public string ServiceName { get; set; } = "";
    public int? UserId { get; set; }
    [Required] public string Action { get; set; } = "";
    public string Details { get; set; } = "";
}

public record ActivityLogDto(int Id, string ServiceName, int? UserId, string Action, string Details, DateTime Timestamp);

// ---------- Analytics ----------

/// <summary>Key figures each service exposes so the Admin service can aggregate platform analytics.</summary>
public record ServiceStatsDto(string Service, bool Online, Dictionary<string, decimal> Metrics);

public record PlatformAnalyticsDto(
    int TotalUsers,
    int ActiveUsers,
    Dictionary<string, int> UsersByRole,
    int ActivityLast24Hours,
    List<ServiceStatsDto> Services,
    List<ActivityLogDto> RecentActivity);
