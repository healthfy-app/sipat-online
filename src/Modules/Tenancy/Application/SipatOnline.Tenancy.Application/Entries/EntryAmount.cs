namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>How many entries, and what they are worth together.</summary>
public sealed record EntryAmount(int Count, decimal Value)
{
    public static EntryAmount Of(IEnumerable<EntryTally> tallies) =>
        tallies.Aggregate(new EntryAmount(0, 0m), (sum, tally) => new EntryAmount(sum.Count + tally.Count, sum.Value + tally.Value));
}
