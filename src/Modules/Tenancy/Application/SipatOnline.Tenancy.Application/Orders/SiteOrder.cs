namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// A purchase made on the site: one SIPAT of a plan for up to <see cref="People"/> people. It becomes a company when, once
/// it is paid, the buyer chooses a password. The charge is the last one made for it, since the way to pay may change;
/// <see cref="CardAttempts"/> is how many times a card typed on the site was sent for it.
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
    Guid? CompanyId = null,
    int CardAttempts = 0)
{
    /// <summary>What people quote back: the day and the end of the id, as 20261212-7F3A9C01.</summary>
    public string Number => $"{CreatedAt:yyyyMMdd}-{Id.ToString("N")[^8..].ToUpperInvariant()}";

    /// <summary>
    /// Whether its charge is a card typed on the site: there is no page nor code for the buyer to pay with, the server
    /// charges it by itself. Its <see cref="PaymentCharge.Until"/> is until when the answer is waited for, and none once it was refused.
    /// </summary>
    public bool HasTypedCard => Method == PaymentMethod.Card && Charge is { PageUrl: null };
}
