using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Http;

namespace AgriConnect.WebClient.Services;

// Supplier role: consumes the Supplier service through the API Gateway.

public sealed class SupplierApi(HttpClient http) : ServiceClientBase(http, "Supplier")
{
    public Task<SupplierProfileDto> RegisterAsync(SupplierRegistrationRequest r) =>
        PostAsync<SupplierRegistrationRequest, SupplierProfileDto>("api/suppliers/register", r);
    public Task<SupplierProfileDto> GetProfileAsync() => GetAsync<SupplierProfileDto>("api/suppliers/me");
    public Task<SupplierDashboardDto> GetDashboardAsync() => GetAsync<SupplierDashboardDto>("api/suppliers/dashboard");

    public Task<List<InventoryItemDto>> GetInventoryAsync() => GetAsync<List<InventoryItemDto>>("api/inventory");
    public Task<InventoryItemDto> GetInventoryItemAsync(int id) => GetAsync<InventoryItemDto>($"api/inventory/{id}");
    public Task<InventoryItemDto> CreateInventoryItemAsync(InventoryItemRequest r) => PostAsync<InventoryItemRequest, InventoryItemDto>("api/inventory", r);
    public Task<InventoryItemDto> UpdateInventoryItemAsync(int id, InventoryItemRequest r) => PutAsync<InventoryItemRequest, InventoryItemDto>($"api/inventory/{id}", r);
    public Task DeleteInventoryItemAsync(int id) => DeleteAsync($"api/inventory/{id}");

    public Task<List<IncomingRequestDto>> GetOpenRequestsAsync() => GetAsync<List<IncomingRequestDto>>("api/requests/open");
    public Task<QuotationDto> CreateQuotationAsync(CreateQuotationRequest r) => PostAsync<CreateQuotationRequest, QuotationDto>("api/quotations", r);
    public Task<List<QuotationDto>> GetMyQuotationsAsync() => GetAsync<List<QuotationDto>>("api/quotations/mine");
    public Task<QuotationDto> WithdrawQuotationAsync(int id) => PostAsync<object, QuotationDto>($"api/quotations/{id}/withdraw", new { });

    public Task<List<DeliveryDto>> GetDeliveriesAsync() => GetAsync<List<DeliveryDto>>("api/deliveries/mine");
    public Task<DeliveryDto> UpdateDeliveryAsync(int id, DeliveryStatus status) =>
        PutAsync<UpdateDeliveryStatusRequest, DeliveryDto>($"api/deliveries/{id}/status", new UpdateDeliveryStatusRequest { Status = status });
}
