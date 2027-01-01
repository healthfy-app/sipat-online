namespace SipatOnline.BuildingBlocks.Application;

/// <summary>Which stretch of a list is asked for: how many to skip and how many to bring, never the whole list at once.</summary>
public sealed record PageRequest(int Offset, int Limit)
{
    /// <summary>The most a list brings at once, unless it says another ceiling.</summary>
    public const int MaximumLimit = 100;

    public bool IsValid => IsWithin(MaximumLimit);

    /// <summary>The same, for a list with a ceiling of its own.</summary>
    public bool IsWithin(int maximum) => Offset >= 0 && Limit >= 1 && Limit <= maximum;

    /// <summary>The page of what is asked for, already read.</summary>
    public Page<T> Of<T>(IReadOnlyList<T> items, int totalCount) => new(items, Offset, Limit, totalCount);

    /// <summary>The page of a list that is whole in memory. What is shown of an item is made only for the ones of the page.</summary>
    public Page<TShown> Cut<T, TShown>(IReadOnlyList<T> whole, Func<T, TShown> shown) => Of([.. whole.Skip(Offset).Take(Limit).Select(shown)], whole.Count);
}
