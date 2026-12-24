using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>What the checkout of another SIPAT of a company fills in, and the partner's prices when the company is a partner's.</summary>
internal sealed record RenewalCheckoutAnswer(string Company, string Key, string? Cnpj, string? Name, string? Email,
    IReadOnlyDictionary<string, IReadOnlyDictionary<int, decimal>>? Prices)
{
    // a company of a partner is charged at the partner's table, which the site does not have
    public static RenewalCheckoutAnswer Of(RenewalCheckout renewal) => new(renewal.Company, renewal.Key, renewal.Cnpj, renewal.Name, renewal.Email,
        renewal.Resale ? PlanPrices.Resale : null);
}
