using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Domain.Orders;

/// <summary>
/// A purchase made on the site: one SIPAT of a plan for up to <see cref="People"/> people. It becomes a company when the buyer
/// chooses a password: once it is paid or, with a boleto, as soon as it is issued, and then the company waits for the
/// operation to let it in (<see cref="Entry"/>). The charge is the last one made for it, since the way to pay may change.
/// A renewal (<see cref="RenewsCompanyId"/>) is bought from the panel of a company that exists: it opens no company, its
/// <see cref="CompanyId"/> is that one from the start, and it only moves the company's date, plan and limit, keeping what the
/// company had (<see cref="PreviousPlan"/>) and the date it gave (<see cref="RenewedAccessUntil"/>) to give it back.
/// One bought from a partner's panel (<see cref="PartnerId"/>) opens a company of that partner, at the partner's table.
/// The first time the company it opened was let in (<see cref="LetInAt"/>) is kept once and never changes.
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
    EntryStatus Entry = EntryStatus.None,
    DateTimeOffset? EntryAt = null,
    bool PaidByHand = false,
    Guid? RenewsCompanyId = null,
    DateOnly? PreviousAccessUntil = null,
    CompanyPlan? PreviousPlan = null,
    int? PreviousPeople = null,
    DateOnly? RenewedAccessUntil = null,
    Guid? PartnerId = null,
    DateTimeOffset? LetInAt = null)
{
    /// <summary>What people quote back: the day and the end of the id, as 20261212-7F3A9C01.</summary>
    public string Number => $"{CreatedAt:yyyyMMdd}-{Id.ToString("N")[^8..].ToUpperInvariant()}";

    /// <summary>Whether it is another SIPAT of a company that exists, bought from its panel.</summary>
    public bool IsRenewal => RenewsCompanyId is not null;

    /// <summary>What a renewal gave its company.</summary>
    public CompanyTerm Given => new(RenewedAccessUntil, Plan, People);

    /// <summary>What the company had before the renewal, kept to give back; null while it did not reopen it, and once it was undone.</summary>
    public CompanyTerm? Previous => PreviousPlan is { } plan ? new CompanyTerm(PreviousAccessUntil, plan, PreviousPeople) : null;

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
    /// Whether the company it opened comes in now and never had before, whatever its entry was until then: its thirty days
    /// start with it. One let back in has the moment kept already, and starts no others.
    /// </summary>
    public bool IsFirstLetIn => this is { Entry: EntryStatus.Allowed, CompanyId: not null, IsRenewal: false, LetInAt: null };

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
    public DateOnly? DueOn => Payment != OrderPaymentStatus.Pending ? null : Charge?.Boleto?.DueOn ?? (IsOwed ? Brasilia.DateOf(CreatedAt) : null);

    /// <summary>Whether that day passed without the payment. A boleto can still be paid after it, until its charge ends.</summary>
    public bool IsOverdueAt(DateTimeOffset now) => DueOn < Brasilia.DateOf(now);

    /// <summary>
    /// This renewal had another one of the same company, now undone, never come. A renewal counts from what the one before it
    /// left, so what this one gave and what it keeps lose the days of the other as the company does: with all of them undone,
    /// in whatever order, the company is as it was before the first. One that came before the other gave an earlier day, and
    /// stays as it is.
    /// </summary>
    public SiteOrder Without(SiteOrder undone)
    {
        if (Previous is not { } kept || undone.Previous is not { } before || !(RenewedAccessUntil > undone.RenewedAccessUntil)) return this;
        var previous = kept.Without(undone.Given, before);
        return this with
        {
            PreviousAccessUntil = previous.Until,
            PreviousPlan = previous.Plan,
            PreviousPeople = previous.People,
            RenewedAccessUntil = Given.Without(undone.Given, before).Until,
        };
    }
}
