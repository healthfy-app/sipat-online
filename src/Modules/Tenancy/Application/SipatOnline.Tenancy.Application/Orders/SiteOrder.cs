using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// A purchase made on the site: one SIPAT of a plan for up to <see cref="People"/> people. It becomes a company when the buyer
/// chooses a password: once it is paid or, with a boleto, as soon as it is issued, and then the company waits for the
/// operation to let it in (<see cref="Entry"/>). The charge is the last one made for it, since the way to pay may change;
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
    int CardAttempts = 0,
    EntryStatus Entry = EntryStatus.None,
    DateTimeOffset? EntryAt = null,
    bool PaidByHand = false)
{
    /// <summary>What people quote back: the day and the end of the id, as 20261212-7F3A9C01.</summary>
    public string Number => $"{CreatedAt:yyyyMMdd}-{Id.ToString("N")[^8..].ToUpperInvariant()}";

    /// <summary>
    /// Whether its charge is a card typed on the site: there is no page nor code for the buyer to pay with, the server
    /// charges it by itself. Its <see cref="PaymentCharge.Until"/> is until when the answer is waited for, and none once it was refused.
    /// </summary>
    public bool HasTypedCard => Method == PaymentMethod.Card && Charge is { PageUrl: null };

    /// <summary>Where the money is, whether its company is open or not.</summary>
    public OrderPaymentStatus Payment => Status switch
    {
        SiteOrderStatus.Pending => OrderPaymentStatus.Pending,
        SiteOrderStatus.Refunded => OrderPaymentStatus.Refunded,
        _ => OrderPaymentStatus.Paid,
    };

    /// <summary>Whether its company, once there is one, may be open: nothing to let in, or let in by the operation.</summary>
    public bool IsLetIn => Entry is EntryStatus.None or EntryStatus.Allowed;

    /// <summary>
    /// Whether it was paid after the operation kept its company out: somebody paid and cannot come in. One kept out after it
    /// paid, as when its time is over, was decided knowing it.
    /// </summary>
    public bool IsPaidAfterBlocked => Entry == EntryStatus.Blocked && Payment == OrderPaymentStatus.Paid && PaidAt > EntryAt;

    /// <summary>Whether its company came in before paying: it has the portal, and owes it.</summary>
    public bool IsOwed => this is { Payment: OrderPaymentStatus.Pending, Entry: EntryStatus.Allowed, CompanyId: not null };

    /// <summary>
    /// The day its money is expected, none once it was paid: the boleto's or, of a company that came in and then left the
    /// boleto for another way to pay, the day it bought.
    /// </summary>
    public DateOnly? DueOn => Payment != OrderPaymentStatus.Pending ? null : Charge?.Boleto?.DueOn ?? (IsOwed ? DayOf(CreatedAt) : null);

    /// <summary>Whether that day passed without the payment. A boleto can still be paid after it, until its charge ends.</summary>
    public bool IsOverdueAt(DateTimeOffset now) => DueOn < DayOf(now);

    private static DateOnly DayOf(DateTimeOffset moment) => DateOnly.FromDateTime(moment.ToOffset(Brasilia.Offset).DateTime);
}
