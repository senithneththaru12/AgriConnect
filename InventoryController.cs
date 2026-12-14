using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Errors;
using AgriConnect.Shared.Http;
using AgriConnect.Shared.Security;
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.SupplierService.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Roles = Roles.Supplier)]
public class InventoryController(SupplierDbContext db, IActivityLogger activity) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<InventoryItemDto>>> GetAll()
    {
        var supplierId = User.GetUserId();
        var items = await db.Inventory.AsNoTracking().Where(i => i.SupplierId == supplierId)
            .OrderBy(i => i.Category).ThenBy(i => i.ItemName).ToListAsync();
        return items.Select(i => i.ToDto()).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InventoryItemDto>> Get(int id) => (await GetOwnedAsync(id)).ToDto();

    [HttpPost]
    public async Task<ActionResult<InventoryItemDto>> Create(InventoryItemRequest request)
    {
        var item = new InventoryItem { SupplierId = User.GetUserId() };
        item.Apply(request);
        db.Inventory.Add(item);
        await db.SaveChangesAsync();
        await activity.LogAsync(item.SupplierId, "InventoryItemAdded", $"{item.ItemName} ({item.StockQuantity} {item.Unit})");
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item.ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<InventoryItemDto>> Update(int id, InventoryItemRequest request)
    {
        var item = await GetOwnedAsync(id);
        item.Apply(request);
        await db.SaveChangesAsync();
        return item.ToDto();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        db.Inventory.Remove(await GetOwnedAsync(id));
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<InventoryItem> GetOwnedAsync(int id)
    {
        var item = await db.Inventory.FindAsync(id) ?? throw ApiException.NotFound("Inventory item");
        if (item.SupplierId != User.GetUserId()) throw ApiException.Forbidden("This item belongs to another supplier.");
        return item;
    }
}
