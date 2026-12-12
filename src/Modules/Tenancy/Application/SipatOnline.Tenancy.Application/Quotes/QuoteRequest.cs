namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// Someone on the site made a quote: who asked, for which company, the plan, the people and the value the PDF wrote, and
/// how it left the page (the file or an e-mail). The operation sees each one and gets an e-mail about it (RAFA-0004).
/// </summary>
public sealed record QuoteRequest(
    Guid Id,
    DateTimeOffset RequestedAt,
    string Name,
    string Email,
    string? Company,
    string? Cnpj,
    CompanyPlan Plan,
    int People,
    decimal Value,
    string Number,
    string Delivery,
    string Origin);
