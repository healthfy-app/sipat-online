namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// What the checkout asks for: the order, the value the buyer saw on the screen and the id of this request, the same if it is sent
/// again. <paramref name="Address"/> is where the request came from, as the server saw it.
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
    string? Address = null);
