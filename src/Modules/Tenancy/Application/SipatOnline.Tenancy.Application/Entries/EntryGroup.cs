using SipatOnline.Tenancy.Domain.Entries;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>The three lists of the operation's screen. The store chooses the orders of each by the rule of <see cref="EntryTally.Place"/>.</summary>
public enum EntryGroup
{
    /// <summary>The ones to decide about, and then the ones that came in and have not paid.</summary>
    Pending,
    Settled,
    Closed,
}
