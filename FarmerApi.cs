using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Http;

namespace AgriConnect.WebClient.Services;

// Farmer role: consumes the Farmer service through the API Gateway.

public sealed class FarmerApi(HttpClient http) : ServiceClientBase(http, "Farmer")
{
    public Task<FarmerProfileDto> RegisterAsync(FarmerRegistrationRequest r) =>
        PostAsync<FarmerRegistrationRequest, FarmerProfileDto>("api/farmers/register", r);
    public Task<FarmerProfileDto> GetProfileAsync() => GetAsync<FarmerProfileDto>("api/farmers/me");
    public Task<FarmerDashboardDto> GetDashboardAsync() => GetAsync<FarmerDashboardDto>("api/farmers/dashboard");

    public Task<List<SupplyRequestDto>> GetMyRequestsAsync() => GetAsync<List<SupplyRequestDto>>("api/supply-requests/mine");
    public Task<SupplyRequestDto> GetRequestAsync(int id) => GetAsync<SupplyRequestDto>($"api/supply-requests/{id}");
    public Task<SupplyRequestDto> CreateRequestAsync(CreateSupplyRequestRequest r) =>
        PostAsync<CreateSupplyRequestRequest, SupplyRequestDto>("api/supply-requests", r);
    public Task<List<QuotationDto>> GetQuotationsAsync(int requestId) =>
        GetAsync<List<QuotationDto>>($"api/supply-requests/{requestId}/quotations");
    public Task<OrderDto> ConfirmOrderAsync(int requestId, int quotationId) =>
        PostAsync<ConfirmOrderRequest, OrderDto>($"api/supply-requests/{requestId}/confirm", new ConfirmOrderRequest { QuotationId = quotationId });
    public Task<SupplyRequestDto> CancelRequestAsync(int requestId) =>
        PostAsync<object, SupplyRequestDto>($"api/supply-requests/{requestId}/cancel", new { });
    public Task<List<OrderDto>> GetOrdersAsync() => GetAsync<List<OrderDto>>("api/orders/mine");

    public Task<List<CropListingDto>> BrowseCropsAsync(string? search, string? region) =>
        GetAsync<List<CropListingDto>>($"api/crops?search={Uri.EscapeDataString(search ?? "")}&region={Uri.EscapeDataString(region ?? "")}");
    public Task<List<CropListingDto>> GetMyCropsAsync() => GetAsync<List<CropListingDto>>("api/crops/mine");
    public Task<CropListingDto> GetCropAsync(int id) => GetAsync<CropListingDto>($"api/crops/{id}");
    public Task<CropListingDto> CreateCropAsync(CropListingRequest r) => PostAsync<CropListingRequest, CropListingDto>("api/crops", r);
    public Task<CropListingDto> UpdateCropAsync(int id, CropListingRequest r) => PutAsync<CropListingRequest, CropListingDto>($"api/crops/{id}", r);
    public Task DeleteCropAsync(int id) => DeleteAsync($"api/crops/{id}");
}
