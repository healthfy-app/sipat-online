namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// What the checkout asks for: the order, the value the buyer saw on the screen and the id of this request, the same if it is sent
/// again. <paramref name="Address"/> is where the request came from, as the server saw it. <paramref name="RenewalTicket"/>, given
/// by a company's panel, makes it another SIPAT of that company. <paramref name="PartnerTicket"/>, given by a partner's panel, makes
/// it a new company of that partner, at the partner's table.
/// </summary>
public sealed record PlaceSiteOrderCommand(
    string? Plan,
    int People,
    decimal Value,
    string? Cnpj,
    string? Company,
    string? Key,
    string? Name,
    string? Email,
    string? Phone,
    string? Method,
    Guid? Request = null,
    string? Address = null,
    string? RenewalTicket = null,
    string? PartnerTicket = null);
