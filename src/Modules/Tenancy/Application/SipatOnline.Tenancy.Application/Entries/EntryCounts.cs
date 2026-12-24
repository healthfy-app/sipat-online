namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>How many entries there are in each place, among the ones a search finds.</summary>
public sealed record EntryCounts(int Deciding, int Owing, int Settled, int Closed)
{
    public static EntryCounts Of(IReadOnlyCollection<EntryTally> tallies)
    {
        return new EntryCounts(In(EntryPlace.Deciding), In(EntryPlace.Owing), In(EntryPlace.Settled), In(EntryPlace.Closed));

        int In(EntryPlace place) => tallies.Where(tally => tally.Place == place).Sum(tally => tally.Count);
    }
}
