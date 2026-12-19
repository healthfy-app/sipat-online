using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>
/// What the checkout posts: the order, the value the buyer saw on the screen and the id of this request, the same if it is
/// sent again, and for another SIPAT of a company, the renewal ticket its panel gave. Never an address: the server reads the one
/// the request came from.
/// </summary>
public sealed record SiteOrderRequest(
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
    string? RenewalTicket = null,
    string? PartnerTicket = null)
{
    public PlaceSiteOrderCommand From(string? address) => new(Plan, People, Value, Cnpj, Company, Key, Name, Email, Phone, Method, Request, address, RenewalTicket,
        PartnerTicket);
}
