namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>What the site sends when the visitor asks for the PDF or for the e-mail, before the PDF is made.</summary>
public sealed record RegisterQuoteRequestCommand(
    string? Name,
    string? Email,
    string? Company,
    string? Cnpj,
    string? Plan,
    int People,
    decimal Value,
    string? Number,
    string? Delivery,
    string? Origin);
