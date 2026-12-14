using AgriConnect.Shared;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.FarmerService.Data;

public class Farmer
{
    /// <summary>Same id as the platform account in the Admin service.</summary>
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Region { get; set; } = "";
    public string FarmName { get; set; } = "";
    public decimal LandSizeAcres { get; set; }
    public string Address { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SupplyRequest
{
    public int Id { get; set; }
    public int FarmerId { get; set; }
    public Farmer Farmer { get; set; } = null!;
    public string ItemName { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "";
    public string DeliveryLocation { get; set; } = "";
    public DateTime PreferredDate { get; set; }
    public string? Notes { get; set; }
    public SupplyRequestStatus Status { get; set; } = SupplyRequestStatus.Submitted;
    public int? OfficerId { get; set; }
    public string? OfficerName { get; set; }
    public string? OfficerComment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Order
{
    public int Id { get; set; }
    public int SupplyRequestId { get; set; }
    public int FarmerId { get; set; }
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = "";
    public int QuotationId { get; set; }
    public string ItemName { get; set; } = "";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public decimal TotalAmount { get; set; }
    public DeliveryStatus DeliveryStatus { get; set; } = DeliveryStatus.Scheduled;
    public DateTime ExpectedDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CropListing
{
    public int Id { get; set; }
    public int FarmerId { get; set; }
    public Farmer Farmer { get; set; } = null!;
    public string CropName { get; set; } = "";
    public string? Variety { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "kg";
    public decimal PricePerUnit { get; set; }
    public DateTime HarvestDate { get; set; }
    public string Location { get; set; } = "";
    public string? Description { get; set; }
    public bool IsAvailable { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Farmer service's own database.</summary>
public class FarmerDbContext(DbContextOptions<FarmerDbContext> options) : DbContext(options)
{
    public DbSet<Farmer> Farmers => Set<Farmer>();
    public DbSet<SupplyRequest> SupplyRequests => Set<SupplyRequest>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<CropListing> CropListings => Set<CropListing>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Farmer>(e =>
        {
            e.HasKey(f => f.UserId);
            e.Property(f => f.UserId).ValueGeneratedNever();
        });
        b.Entity<SupplyRequest>(e =>
        {
            e.Property(r => r.Status).HasConversion<string>();
            e.HasIndex(r => new { r.FarmerId, r.Status });
        });
        b.Entity<Order>(e =>
        {
            e.Property(o => o.DeliveryStatus).HasConversion<string>();
            e.HasIndex(o => o.FarmerId);
        });
        b.Entity<CropListing>().HasIndex(c => new { c.IsAvailable, c.CropName });
    }
}

public static class FarmerSeeder
{
    public static void Seed(FarmerDbContext db)
    {
        if (db.Farmers.Any()) return;

        db.Farmers.AddRange(
            new Farmer { UserId = 2, FullName = "Sunil Perera", Email = "farmer@agriconnect.lk", Phone = "0771234567", Region = "Anuradhapura", FarmName = "Perera Paddy Fields", LandSizeAcres = 5.5m, Address = "No 12, Thambuttegama Road, Anuradhapura" },
            new Farmer { UserId = 3, FullName = "Kamala Wijesinghe", Email = "farmer2@agriconnect.lk", Phone = "0772345678", Region = "Kurunegala", FarmName = "Wijesinghe Coconut Estate", LandSizeAcres = 12m, Address = "Wariyapola Road, Kurunegala" });

        var today = DateTime.Today;
        db.CropListings.AddRange(
            new CropListing { FarmerId = 2, CropName = "Paddy", Variety = "BG 360 (Keeri Samba)", Quantity = 2500, Unit = "kg", PricePerUnit = 135, HarvestDate = today.AddDays(-5), Location = "Thambuttegama, Anuradhapura", Description = "Freshly harvested and sun dried. Moisture below 14%." },
            new CropListing { FarmerId = 2, CropName = "Big Onion", Variety = "Hybrid 62", Quantity = 800, Unit = "kg", PricePerUnit = 210, HarvestDate = today.AddDays(-2), Location = "Thambuttegama, Anuradhapura", Description = "Grade A, cured for 10 days." },
            new CropListing { FarmerId = 2, CropName = "Green Gram", Quantity = 300, Unit = "kg", PricePerUnit = 560, HarvestDate = today.AddDays(-12), Location = "Anuradhapura", Description = "Cleaned and packed in 25kg bags." },
            new CropListing { FarmerId = 3, CropName = "Coconut", Variety = "Tall x Dwarf", Quantity = 5000, Unit = "units", PricePerUnit = 95, HarvestDate = today.AddDays(-1), Location = "Wariyapola, Kurunegala", Description = "Bulk lots available weekly." },
            new CropListing { FarmerId = 3, CropName = "Banana", Variety = "Ambul", Quantity = 600, Unit = "kg", PricePerUnit = 180, HarvestDate = today, Location = "Kurunegala", Description = "Organic, no chemical ripening." });
        db.SaveChanges();
    }
}
