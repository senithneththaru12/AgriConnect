using AgriConnect.Shared.Contracts;

namespace AgriConnect.WebClient.Models;

public record RequestDetailsViewModel(SupplyRequestDto Request, List<QuotationDto> Quotations, OrderDto? Order);
