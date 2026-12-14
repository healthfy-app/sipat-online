using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// The quote as a PDF, for the e-mail that carries it. The server draws it from what it keeps, and never takes a file from
/// the page: the door of the quotes is open to anyone, and SIPAT Online would be sending whatever was put in it.
/// </summary>
public interface IQuoteDocument
{
    byte[] Render(QuoteRequest request, PaymentsState ways);
}
