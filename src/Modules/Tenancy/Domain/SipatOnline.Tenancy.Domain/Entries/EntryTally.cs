using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Domain.Entries;

/// <summary>
/// How many entries stand in the same way, and what they are worth together. The database counts them; the numbers of the
/// screen are made of these, so what each one means is said here and not in a query.
/// </summary>
public sealed record EntryTally(EntryStatus Entry, SiteOrderStatus Status, bool HasCompany, bool IsPaidAfterBlocked, bool IsOverdue, int Count, decimal Value)
{
    public EntryPlace Place => this switch
    {
        { IsPaidAfterBlocked: true } => EntryPlace.Deciding,
        { Entry: EntryStatus.Blocked } or { Status: SiteOrderStatus.Refunded } => EntryPlace.Closed,
        { Entry: EntryStatus.Waiting } => EntryPlace.Deciding,
        { Status: SiteOrderStatus.Pending } => EntryPlace.Owing,
        _ => EntryPlace.Settled,
    };

    /// <summary>Whether there is somebody at the door now: a buyer who has not created the password yet has no portal to come into.</summary>
    public bool IsReady => Place == EntryPlace.Deciding && (HasCompany || IsPaidAfterBlocked);

    /// <summary>The number of the top these are counted in; none for the rest of the pending ones and for what is not pending.</summary>
    public EntryFigure? Figure => this switch
    {
        { IsReady: true } => EntryFigure.Ready,
        { Place: EntryPlace.Owing, HasCompany: true } => IsOverdue ? EntryFigure.Late : EntryFigure.Due,
        _ => null,
    };
}
