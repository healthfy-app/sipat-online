namespace SipatOnline.BuildingBlocks.Application;

/// <summary>Which stretch of a list is asked for: how many to skip and how many to bring, never the whole list at once.</summary>
public sealed record PageRequest(int Offset, int Limit)
{
    public const int MaximumLimit = 100;

    public bool IsValid => Offset >= 0 && Limit is >= 1 and <= MaximumLimit;

    /// <summary>The page of what is asked for, already read.</summary>
    public Page<T> Of<T>(IReadOnlyList<T> items, int totalCount) => new(items, Offset, Limit, totalCount);
}
