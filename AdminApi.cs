using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Http;

namespace AgriConnect.WebClient.Services;

// Admin role: consumes the Admin service (login, users, activity, analytics) through the API Gateway.

public sealed class AuthApi(HttpClient http) : ServiceClientBase(http, "Admin")
{
    public Task<LoginResponse> LoginAsync(LoginRequest request) =>
        PostAsync<LoginRequest, LoginResponse>("api/auth/login", request);
}

public sealed class AdminApi(HttpClient http) : ServiceClientBase(http, "Admin")
{
    public Task<PlatformAnalyticsDto> GetAnalyticsAsync() => GetAsync<PlatformAnalyticsDto>("api/analytics/summary");
    public Task<List<UserDto>> GetUsersAsync(string? role, string? search) =>
        GetAsync<List<UserDto>>($"api/users?role={Uri.EscapeDataString(role ?? "")}&search={Uri.EscapeDataString(search ?? "")}");
    public Task<UserDto> SetUserStatusAsync(int id, bool isActive) =>
        PutAsync<UpdateUserStatusRequest, UserDto>($"api/users/{id}/status", new UpdateUserStatusRequest { IsActive = isActive });
    public Task<UserDto> CreateOfficerAsync(CreateOfficerRequest r) => PostAsync<CreateOfficerRequest, UserDto>("api/users/officers", r);
    public Task<List<ActivityLogDto>> GetActivityAsync(string? service) =>
        GetAsync<List<ActivityLogDto>>($"api/activity?take=200&service={Uri.EscapeDataString(service ?? "")}");
}
