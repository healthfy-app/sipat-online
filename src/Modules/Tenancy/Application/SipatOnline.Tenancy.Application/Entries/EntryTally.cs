using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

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
}
