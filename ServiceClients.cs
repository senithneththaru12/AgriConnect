using AgriConnect.Shared;
using AgriConnect.Shared.Contracts;
using AgriConnect.Shared.Http;

namespace AgriConnect.FarmerService.Clients;

/// <summary>Farmer → Admin: account creation during registration.</summary>
public sealed class AdminClient(HttpClient http) : ServiceClientBase(http, "Admin")
{
    public Task<CreateUserResponse> CreateUserAsync(CreateUserRequest request) =>
        PostAsync<CreateUserRequest, CreateUserResponse>("api/internal/users", request);

    public Task DeleteUserAsync(int userId) => DeleteAsync($"api/internal/users/{userId}");
}

/// <summary>Farmer → Supplier: publishes requests, reads quotations, accepts the chosen one.</summary>
public sealed class SupplierClient(HttpClient http) : ServiceClientBase(http, "Supplier")
{
    public Task PublishRequestAsync(SupplyRequestDto request) => PostAsync("api/internal/requests", request);

    public Task UpdateRequestStatusAsync(int supplyRequestId, SupplyRequestStatus status) =>
        PutAsync($"api/internal/requests/{supplyRequestId}/status", new RequestStatusUpdate { Status = status });

    public Task<List<QuotationDto>> GetQuotationsAsync(int supplyRequestId) =>
        GetAsync<List<QuotationDto>>($"api/internal/quotations/by-request/{supplyRequestId}");

    public Task<DeliveryDto> AcceptQuotationAsync(int quotationId, AcceptQuotationRequest request) =>
        PostAsync<AcceptQuotationRequest, DeliveryDto>($"api/internal/quotations/{quotationId}/accept", request);
}

/// <summary>Farmer → Officer: sends requests for verification.</summary>
public sealed class OfficerClient(HttpClient http) : ServiceClientBase(http, "Officer")
{
    public Task SubmitForVerificationAsync(SupplyRequestDto request) => PostAsync("api/internal/verifications", request);

    public Task WithdrawAsync(int supplyRequestId) =>
        DeleteAsync($"api/internal/verifications/by-request/{supplyRequestId}");
}
