using AgriConnect.Shared.Contracts;

namespace AgriConnect.WebClient.Models;

public class QuoteViewModel
{
    public IncomingRequestDto Request { get; set; } = null!;
    public CreateQuotationRequest Quotation { get; set; } = new();
}
