namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>What the checkout sends: the order, the value the buyer saw on the screen and the id of this request, the same if it is sent again.</summary>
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
    Guid? Request = null);
