using AgriConnect.Shared.Contracts;

namespace AgriConnect.WebClient.Models;

public record MarketplaceViewModel(List<CropListingDto> Listings, string? Search, string? Region);
