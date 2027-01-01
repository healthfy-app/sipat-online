namespace SipatOnline.Tenancy.Domain.Entries;

/// <summary>
/// The numbers at the top of the operation's screen, of every entry and not only of the page. What is owed is of who already
/// has the portal, as in the finance: without one there is nothing to charge.
/// </summary>
/// <param name="Ready">The ones to decide about now.</param>
/// <param name="Unready">The ones whose buyer has not created the password yet.</param>
/// <param name="Due">What is owed and still in time.</param>
/// <param name="Late">What is owed and is past its day.</param>
public sealed record EntryNumbers(int Ready, int Unready, int Settled, EntryAmount Due, EntryAmount Late)
{
    public static EntryNumbers Of(IReadOnlyCollection<EntryTally> tallies)
    {
        var (counts, figures) = (EntryCounts.Of(tallies), tallies.ToLookup(tally => tally.Figure));
        var ready = EntryAmount.Of(figures[EntryFigure.Ready]).Count;
        return new EntryNumbers(ready, counts.Deciding - ready, counts.Settled, EntryAmount.Of(figures[EntryFigure.Due]), EntryAmount.Of(figures[EntryFigure.Late]));
    }
}
