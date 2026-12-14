using AgriConnect.FarmerService.Data;
using AgriConnect.Shared.Contracts;

namespace AgriConnect.FarmerService.Services;

public static class Mappings
{
    public static FarmerProfileDto ToDto(this Farmer f) =>
        new(f.UserId, f.FullName, f.Email, f.Phone, f.Region, f.FarmName, f.LandSizeAcres, f.Address);

    /// <summary>Requires <see cref="SupplyRequest.Farmer"/> to be loaded.</summary>
    public static SupplyRequestDto ToDto(this SupplyRequest r) =>
        new(r.Id, r.FarmerId, r.Farmer.FullName, r.Farmer.Region, r.ItemName, r.Category, r.Quantity, r.Unit,
            r.DeliveryLocation, r.PreferredDate, r.Notes, r.Status, r.OfficerName, r.OfficerComment, r.CreatedAt);

    public static OrderDto ToDto(this Order o) =>
        new(o.Id, o.SupplyRequestId, o.FarmerId, o.SupplierId, o.SupplierName, o.QuotationId, o.ItemName,
            o.Quantity, o.Unit, o.UnitPrice, o.TotalAmount, o.DeliveryStatus, o.ExpectedDeliveryDate, o.CreatedAt);

    /// <summary>Requires <see cref="CropListing.Farmer"/> to be loaded.</summary>
    public static CropListingDto ToDto(this CropListing c) =>
        new(c.Id, c.FarmerId, c.Farmer.FullName, c.Farmer.Phone, c.Farmer.Email, c.Farmer.Region,
            c.CropName, c.Variety, c.Quantity, c.Unit, c.PricePerUnit, c.HarvestDate, c.Location,
            c.Description, c.IsAvailable, c.CreatedAt);

    public static void Apply(this CropListing c, CropListingRequest r)
    {
        c.CropName = r.CropName.Trim();
        c.Variety = r.Variety?.Trim();
        c.Quantity = r.Quantity;
        c.Unit = r.Unit;
        c.PricePerUnit = r.PricePerUnit;
        c.HarvestDate = r.HarvestDate;
        c.Location = r.Location.Trim();
        c.Description = r.Description?.Trim();
        c.IsAvailable = r.IsAvailable;
    }
}
