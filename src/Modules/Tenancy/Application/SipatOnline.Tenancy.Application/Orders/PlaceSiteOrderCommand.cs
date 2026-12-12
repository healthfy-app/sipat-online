namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>What the checkout sends: the order, and the value the buyer saw on the screen.</summary>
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
    string? Method);
