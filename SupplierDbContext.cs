using AgriConnect.Shared;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.SupplierService.Data;

public class Supplier
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Region { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string BusinessRegNo { get; set; } = "";
    public string Address { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class InventoryItem
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public string ItemName { get; set; } = "";
    public string Category { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal StockQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal ReorderLevel { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsLowStock => StockQuantity <= ReorderLevel;

    /// <summary>Loose match between a farmer's free-text item and an inventory item name.</summary>
    public bool Matches(string requestedItem) =>
        ItemName.Contains(requestedItem, StringComparison.OrdinalIgnoreCase)
        || requestedItem.Contains(ItemName, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Local read-model copy of a farmer's supply request, received from the Farmer service.</summary>
public class IncomingRequest
{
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
    public SupplyRequestStatus Status { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    public bool AcceptsQuotations => Status is SupplyRequestStatus.Submitted or SupplyRequestStatus.Approved;
}

public class Quotation
{
    public int Id { get; set; }
    public int SupplyRequestId { get; set; }
    public IncomingRequest Request { get; set; } = null!;
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public decimal UnitPrice { get; set; }
    public decimal AvailableQuantity { get; set; }
    public int EstimatedDeliveryDays { get; set; }
    public string? Notes { get; set; }
    public QuotationStatus Status { get; set; } = QuotationStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public decimal QuotedQuantity => Math.Min(Request.Quantity, AvailableQuantity);
    public decimal TotalPrice => Math.Round(UnitPrice * QuotedQuantity, 2);
}

public class Delivery
{
    public int Id { get; set; }
    public int QuotationId { get; set; }
    public int SupplyRequestId { get; set; }
    public int FarmerOrderId { get; set; }
    public int FarmerId { get; set; }
    public string FarmerName { get; set; } = "";
    public int SupplierId { get; set; }
    public string ItemName { get; set; } = "";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string DeliveryLocation { get; set; } = "";
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Scheduled;
    public DateTime ExpectedDate { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Supplier service's own database.</summary>
public class SupplierDbContext(DbContextOptions<SupplierDbContext> options) : DbContext(options)
{
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();
    public DbSet<IncomingRequest> IncomingRequests => Set<IncomingRequest>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Supplier>(e =>
        {
            e.HasKey(s => s.UserId);
            e.Property(s => s.UserId).ValueGeneratedNever();
        });
        b.Entity<InventoryItem>().HasIndex(i => i.SupplierId);
        b.Entity<IncomingRequest>(e =>
        {
            e.HasKey(r => r.SupplyRequestId);
            e.Property(r => r.SupplyRequestId).ValueGeneratedNever();
            e.Property(r => r.Status).HasConversion<string>();
            e.HasIndex(r => new { r.Region, r.Status });
        });
        b.Entity<Quotation>(e =>
        {
            e.Property(q => q.Status).HasConversion<string>();
            e.HasIndex(q => new { q.SupplyRequestId, q.SupplierId });
        });
        b.Entity<Delivery>(e =>
        {
            e.Property(d => d.Status).HasConversion<string>();
            e.HasIndex(d => d.SupplierId);
        });
    }
}

public static class SupplierSeeder
{
    public static void Seed(SupplierDbContext db)
    {
        if (db.Suppliers.Any()) return;

        db.Suppliers.AddRange(
            new Supplier { UserId = 4, FullName = "Nimal Fernando", Email = "supplier@agriconnect.lk", Phone = "0713456789", Region = "Anuradhapura", CompanyName = "Green Agro Supplies (Pvt) Ltd", BusinessRegNo = "PV-10234", Address = "Main Street, Anuradhapura" },
            new Supplier { UserId = 5, FullName = "Ayesha Rahman", Email = "supplier2@agriconnect.lk", Phone = "0714567890", Region = "Anuradhapura", CompanyName = "Rajarata Fertilizer Centre", BusinessRegNo = "PV-20871", Address = "Kurunegala Road, Anuradhapura" });

        db.Inventory.AddRange(
            new InventoryItem { SupplierId = 4, ItemName = "Urea Fertilizer", Category = "Fertilizer", Unit = "kg", StockQuantity = 4000, UnitPrice = 152, ReorderLevel = 500 },
            new InventoryItem { SupplierId = 4, ItemName = "TSP Fertilizer", Category = "Fertilizer", Unit = "kg", StockQuantity = 1500, UnitPrice = 175, ReorderLevel = 300 },
            new InventoryItem { SupplierId = 4, ItemName = "BG 360 Paddy Seeds", Category = "Seeds", Unit = "kg", StockQuantity = 600, UnitPrice = 240, ReorderLevel = 100 },
            new InventoryItem { SupplierId = 4, ItemName = "Knapsack Sprayer 16L", Category = "Equipment", Unit = "units", StockQuantity = 8, UnitPrice = 9500, ReorderLevel = 10 },
            new InventoryItem { SupplierId = 5, ItemName = "Urea Fertilizer", Category = "Fertilizer", Unit = "kg", StockQuantity = 2500, UnitPrice = 148, ReorderLevel = 400 },
            new InventoryItem { SupplierId = 5, ItemName = "MOP Fertilizer", Category = "Fertilizer", Unit = "kg", StockQuantity = 1200, UnitPrice = 168, ReorderLevel = 200 },
            new InventoryItem { SupplierId = 5, ItemName = "Drip Irrigation Kit", Category = "Irrigation", Unit = "units", StockQuantity = 25, UnitPrice = 18500, ReorderLevel = 5 });
        db.SaveChanges();
    }
}
