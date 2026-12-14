using AgriConnect.Shared;
using Microsoft.AspNetCore.Identity;

namespace AgriConnect.AdminService.Data;

/// <summary>
/// Demo accounts. The same user ids are used as profile keys in the Farmer, Supplier and
/// Officer databases so the seeded data lines up across services.
/// All demo accounts use the password <see cref="DemoPassword"/>.
/// </summary>
public static class AdminSeeder
{
    public const string DemoPassword = "Password@123";

    public static void Seed(AdminDbContext db, IPasswordHasher<UserAccount> hasher)
    {
        if (db.Users.Any()) return;

        var users = new List<UserAccount>
        {
            new() { Id = 1, FullName = "System Administrator", Email = "admin@agriconnect.lk", Phone = "0112000000", Role = Roles.Admin, Region = "Kandy" },
            new() { Id = 2, FullName = "Sunil Perera", Email = "farmer@agriconnect.lk", Phone = "0771234567", Role = Roles.Farmer, Region = "Anuradhapura" },
            new() { Id = 3, FullName = "Kamala Wijesinghe", Email = "farmer2@agriconnect.lk", Phone = "0772345678", Role = Roles.Farmer, Region = "Kurunegala" },
            new() { Id = 4, FullName = "Nimal Fernando", Email = "supplier@agriconnect.lk", Phone = "0713456789", Role = Roles.Supplier, Region = "Anuradhapura" },
            new() { Id = 5, FullName = "Ayesha Rahman", Email = "supplier2@agriconnect.lk", Phone = "0714567890", Role = Roles.Supplier, Region = "Anuradhapura" },
            new() { Id = 6, FullName = "Dr. Ruwan Jayasuriya", Email = "officer@agriconnect.lk", Phone = "0255678901", Role = Roles.Officer, Region = "Anuradhapura" },
            new() { Id = 7, FullName = "Ishara Bandara", Email = "officer2@agriconnect.lk", Phone = "0376789012", Role = Roles.Officer, Region = "Kurunegala" }
        };
        foreach (var u in users)
            u.PasswordHash = hasher.HashPassword(u, DemoPassword);

        db.Users.AddRange(users);
        db.ActivityLogs.Add(new ActivityLog { ServiceName = "Admin", Action = "SystemSeeded", Details = "Demo accounts created" });
        db.SaveChanges();
    }
}
