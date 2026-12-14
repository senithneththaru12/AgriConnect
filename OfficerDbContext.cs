using AgriConnect.Shared;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.OfficerService.Data;

public class Officer
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Region { get; set; } = "";
    public string Designation { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Verification
{
    public int Id { get; set; }
    public int SupplyRequestId { get; set; }
    public int FarmerId { get; set; }
    public string FarmerName { get; set; } = "";
    public string Region { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "";
    public string DeliveryLocation { get; set; } = "";
    public DateTime PreferredDate { get; set; }
    public string? Notes { get; set; }

    public int? OfficerId { get; set; }
    public Officer? Officer { get; set; }
    public VerificationStatus Status { get; set; } = VerificationStatus.Pending;
    /// <summary>Automatic compliance flags, stored as a ';' separated list.</summary>
    public string ComplianceFlags { get; set; } = "";
    public bool? QualityStandardsMet { get; set; }
    public bool? QuantityReasonable { get; set; }
    public bool? SupplierCompliant { get; set; }
    public string? Comments { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }

    public List<string> FlagList =>
        ComplianceFlags.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}

public class Recommendation
{
    public int Id { get; set; }
    public int OfficerId { get; set; }
    public string OfficerName { get; set; } = "";
    public int? FarmerId { get; set; }
    public string? FarmerName { get; set; }
    public string? Region { get; set; }
    public string Category { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Officer service's own database.</summary>
public class OfficerDbContext(DbContextOptions<OfficerDbContext> options) : DbContext(options)
{
    public DbSet<Officer> Officers => Set<Officer>();
    public DbSet<Verification> Verifications => Set<Verification>();
    public DbSet<Recommendation> Recommendations => Set<Recommendation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Officer>(e =>
        {
            e.HasKey(o => o.UserId);
            e.Property(o => o.UserId).ValueGeneratedNever();
        });
        b.Entity<Verification>(e =>
        {
            e.HasIndex(v => v.SupplyRequestId).IsUnique();
            e.HasIndex(v => new { v.Region, v.Status });
            e.Property(v => v.Status).HasConversion<string>();
            e.Ignore(v => v.FlagList);
        });
        b.Entity<Recommendation>().HasIndex(r => new { r.FarmerId, r.Region });
    }
}

public static class OfficerSeeder
{
    public static void Seed(OfficerDbContext db)
    {
        if (db.Officers.Any()) return;

        db.Officers.AddRange(
            new Officer { UserId = 6, FullName = "Dr. Ruwan Jayasuriya", Email = "officer@agriconnect.lk", Phone = "0255678901", Region = "Anuradhapura", Designation = "Agriculture Instructor" },
            new Officer { UserId = 7, FullName = "Ishara Bandara", Email = "officer2@agriconnect.lk", Phone = "0376789012", Region = "Kurunegala", Designation = "Assistant Director of Agriculture" });

        db.Recommendations.AddRange(
            new Recommendation { OfficerId = 6, OfficerName = "Dr. Ruwan Jayasuriya", Region = "Anuradhapura", Category = "Weather Alert", Title = "Maha season rainfall advisory", Content = "Above-average rainfall is expected over the next two weeks. Clear field drainage channels and postpone urea top-dressing until heavy rains pass to avoid nutrient wash-off." },
            new Recommendation { OfficerId = 6, OfficerName = "Dr. Ruwan Jayasuriya", FarmerId = 2, FarmerName = "Sunil Perera", Region = "Anuradhapura", Category = "Soil Health", Title = "Soil test before next paddy cycle", Content = "Your last harvest showed signs of potassium deficiency. Please bring a soil sample to the Thambuttegama agrarian centre for free testing before purchasing MOP fertilizer." },
            new Recommendation { OfficerId = 7, OfficerName = "Ishara Bandara", Region = "Kurunegala", Category = "Pest Control", Title = "Coconut red weevil monitoring", Content = "Red palm weevil activity reported in Wariyapola. Inspect crowns weekly and report infestations to the Coconut Development Officer." });
        db.SaveChanges();
    }
}
