using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Endpoints.Quotes;

/// <summary>A quote of the site in the operation's list, the plan by its name.</summary>
internal sealed record QuoteRequestAnswer(
    Guid Id,
    DateTimeOffset RequestedAt,
    string Name,
    string Email,
    string? Company,
    string? Cnpj,
    string Plan,
    int People,
    decimal Value,
    string Number,
    string Delivery,
    string Origin)
{
    public static QuoteRequestAnswer Of(QuoteRequest request) => new(
        request.Id,
        request.RequestedAt,
        request.Name,
        request.Email,
        request.Company,
        request.Cnpj,
        request.Plan.ToString(),
        request.People,
        request.Value,
        request.Number,
        request.Delivery,
        request.Origin);
}
