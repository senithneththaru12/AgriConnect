using AgriConnect.FarmerService.Data;
using AgriConnect.FarmerService.Services;
using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.FarmerService.Controllers;

/// <summary>Crop marketplace: farmers publish harvests, buyers and suppliers browse and contact farmers.</summary>
[ApiController]
[Route("api/crops")]
public class CropsController(FarmerDbContext db, IActivityLogger activity) : ControllerBase
{
    /// <summary>Public marketplace search (no login required for buyers).</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<CropListingDto>>> Browse([FromQuery] string? search, [FromQuery] string? region)
    {
        var query = db.CropListings.AsNoTracking().Include(c => c.Farmer).Where(c => c.IsAvailable);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.CropName.Contains(search) || (c.Variety != null && c.Variety.Contains(search)));
        if (!string.IsNullOrWhiteSpace(region))
            query = query.Where(c => c.Farmer.Region == region);

        var list = await query.OrderByDescending(c => c.HarvestDate).ToListAsync();
        return list.Select(c => c.ToDto()).ToList();
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CropListingDto>> Get(int id) =>
        (await db.CropListings.AsNoTracking().Include(c => c.Farmer).FirstOrDefaultAsync(c => c.Id == id)
         ?? throw ApiException.NotFound("Crop listing")).ToDto();

    [HttpGet("mine")]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<ActionResult<List<CropListingDto>>> Mine()
    {
        var farmerId = User.GetUserId();
        var list = await db.CropListings.AsNoTracking().Include(c => c.Farmer)
            .Where(c => c.FarmerId == farmerId).OrderByDescending(c => c.Id).ToListAsync();
        return list.Select(c => c.ToDto()).ToList();
    }

    [HttpPost]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<ActionResult<CropListingDto>> Create(CropListingRequest request)
    {
        var farmer = await db.Farmers.FindAsync(User.GetUserId()) ?? throw ApiException.NotFound("Farmer profile");
        var listing = new CropListing { Farmer = farmer, FarmerId = farmer.UserId };
        listing.Apply(request);
        db.CropListings.Add(listing);
        await db.SaveChangesAsync();

        await activity.LogAsync(farmer.UserId, "CropListed", $"{listing.Quantity} {listing.Unit} of {listing.CropName}");
        return CreatedAtAction(nameof(Get), new { id = listing.Id }, listing.ToDto());
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<ActionResult<CropListingDto>> Update(int id, CropListingRequest request)
    {
        var listing = await GetOwnedAsync(id);
        listing.Apply(request);
        await db.SaveChangesAsync();
        return listing.ToDto();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Farmer)]
    public async Task<IActionResult> Delete(int id)
    {
        var listing = await GetOwnedAsync(id);
        db.CropListings.Remove(listing);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<CropListing> GetOwnedAsync(int id)
    {
        var listing = await db.CropListings.Include(c => c.Farmer).FirstOrDefaultAsync(c => c.Id == id)
                      ?? throw ApiException.NotFound("Crop listing");
        if (listing.FarmerId != User.GetUserId()) throw ApiException.Forbidden("This listing belongs to another farmer.");
        return listing;
    }
}
