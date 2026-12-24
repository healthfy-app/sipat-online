namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>
/// What the checkout of a renewal shows and fills in: the company and its address, which are not to be changed, and who
/// bought last, when the company ever bought on the site, which the buyer may change. Nothing else of the company.
/// </summary>
public sealed record RenewalCheckout(string Company, string Key, string? Cnpj, string? Name, string? Email, bool Resale = false);
