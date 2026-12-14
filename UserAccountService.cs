using AgriConnect.AdminService.Data;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.AdminService.Services;

/// <summary>Business logic for creating / removing platform accounts (reused by public and internal endpoints).</summary>
public sealed class UserAccountService(AdminDbContext db, IPasswordHasher<UserAccount> hasher)
{
    private static readonly string[] SelfServiceRoles = [Roles.Farmer, Roles.Supplier, Roles.Officer];

    public async Task<UserAccount> CreateAsync(CreateUserRequest request)
    {
        if (!SelfServiceRoles.Contains(request.Role))
            throw ApiException.BadRequest($"Accounts with role '{request.Role}' cannot be created this way.");
        if (!Lookups.Regions.Contains(request.Region))
            throw ApiException.BadRequest($"Unknown region '{request.Region}'.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
            throw ApiException.Conflict("An account with this email address already exists.");

        var user = new UserAccount
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            Role = request.Role,
            Region = request.Region
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public async Task DeleteAsync(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return;
        db.Users.Remove(user);
        await db.SaveChangesAsync();
    }
}

public static class UserMappings
{
    public static UserDto ToDto(this UserAccount u) =>
        new(u.Id, u.FullName, u.Email, u.Phone, u.Role, u.Region, u.IsActive, u.CreatedAt);
}
