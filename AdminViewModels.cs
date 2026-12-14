using AgriConnect.Shared.Contracts;

namespace AgriConnect.WebClient.Models;

public record UsersViewModel(List<UserDto> Users, string? Role, string? Search);

public record ActivityViewModel(List<ActivityLogDto> Entries, string? Service);
