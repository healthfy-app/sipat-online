namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// A purchase made on the site: one SIPAT of a plan for up to <see cref="People"/> people. It becomes a company when, once
/// it is paid, the buyer chooses a password. The charge is the last one made for it, since the way to pay may change.
/// </summary>
public sealed record SiteOrder(
    Guid Id,
    DateTimeOffset CreatedAt,
    SiteOrderStatus Status,
    CompanyPlan Plan,
    int People,
    decimal Value,
    SiteBuyer Buyer,
    PaymentMethod Method,
    PaymentCharge? Charge = null,
    DateTimeOffset? PaidAt = null,
    Guid? CompanyId = null)
{
    /// <summary>What people quote back: the day and the end of the id, as 20261212-7F3A9C01.</summary>
    public string Number => $"{CreatedAt:yyyyMMdd}-{Id.ToString("N")[^8..].ToUpperInvariant()}";
}
