using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.WebClient.Infrastructure;
using AgriConnect.WebClient.Models;
using AgriConnect.WebClient.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.WebClient.Controllers;

[Authorize(Roles = Roles.Supplier)]
public class SupplierController(SupplierApi supplierApi) : AppController
{
    public async Task<IActionResult> Dashboard()
    {
        ViewBag.Profile = await supplierApi.GetProfileAsync();
        return View(await supplierApi.GetDashboardAsync());
    }

    // ----- Inventory -----

    public async Task<IActionResult> Inventory() => View(await supplierApi.GetInventoryAsync());

    [HttpGet]
    public async Task<IActionResult> InventoryForm(int? id)
    {
        if (id is null) return View(new InventoryItemRequest());
        var i = await supplierApi.GetInventoryItemAsync(id.Value);
        ViewBag.Id = id;
        return View(new InventoryItemRequest
        {
            ItemName = i.ItemName, Category = i.Category, Unit = i.Unit, StockQuantity = i.StockQuantity,
            UnitPrice = i.UnitPrice, ReorderLevel = i.ReorderLevel
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> InventoryForm(int? id, InventoryItemRequest model)
    {
        ViewBag.Id = id;
        var ok = await TryApiAsync(() => id is null
            ? supplierApi.CreateInventoryItemAsync(model)
            : supplierApi.UpdateInventoryItemAsync(id.Value, model));
        if (!ok) return View(model);
        Success(id is null ? $"{model.ItemName} added to inventory." : $"{model.ItemName} updated.");
        return RedirectToAction(nameof(Inventory));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteInventoryItem(int id)
    {
        await supplierApi.DeleteInventoryItemAsync(id);
        Success("Item removed from inventory.");
        return RedirectToAction(nameof(Inventory));
    }

    // ----- Quotations -----

    public async Task<IActionResult> OpenRequests() => View(await supplierApi.GetOpenRequestsAsync());

    [HttpGet]
    public async Task<IActionResult> Quote(int id)
    {
        var request = (await supplierApi.GetOpenRequestsAsync()).FirstOrDefault(r => r.SupplyRequestId == id);
        if (request is null)
        {
            TempData["Error"] = "This request is no longer open for quotations.";
            return RedirectToAction(nameof(OpenRequests));
        }
        return View(new QuoteViewModel
        {
            Request = request,
            Quotation = new CreateQuotationRequest
            {
                SupplyRequestId = id,
                UnitPrice = request.SuggestedUnitPrice ?? 0,
                AvailableQuantity = Math.Min(request.Quantity, request.StockAvailable ?? request.Quantity)
            }
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Quote(int id, [Bind(Prefix = "Quotation")] CreateQuotationRequest model)
    {
        // The request id comes from the route; don't let a missing form value fail validation.
        model.SupplyRequestId = id;
        ModelState.Remove("Quotation.SupplyRequestId");
        if (await TryApiAsync(() => supplierApi.CreateQuotationAsync(model)))
        {
            Success($"Quotation sent for request #{id}.");
            return RedirectToAction(nameof(Quotations));
        }
        var request = (await supplierApi.GetOpenRequestsAsync()).FirstOrDefault(r => r.SupplyRequestId == id);
        if (request is null) return RedirectToAction(nameof(OpenRequests));
        return View(new QuoteViewModel { Request = request, Quotation = model });
    }

    public async Task<IActionResult> Quotations() => View(await supplierApi.GetMyQuotationsAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> WithdrawQuotation(int id)
    {
        await supplierApi.WithdrawQuotationAsync(id);
        Success($"Quotation #{id} withdrawn.");
        return RedirectToAction(nameof(Quotations));
    }

    // ----- Deliveries -----

    public async Task<IActionResult> Deliveries() => View(await supplierApi.GetDeliveriesAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDelivery(int id, DeliveryStatus status)
    {
        await supplierApi.UpdateDeliveryAsync(id, status);
        Success($"Delivery #{id} marked as {Ui.Words(status)}. The farmer has been updated.");
        return RedirectToAction(nameof(Deliveries));
    }
}
