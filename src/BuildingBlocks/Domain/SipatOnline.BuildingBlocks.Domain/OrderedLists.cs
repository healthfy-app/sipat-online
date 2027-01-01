namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>A list that is whole in memory, put in the order of one of its columns. The ones that draw stay in the order they came in.</summary>
public static class OrderedLists
{
    public static IReadOnlyList<T> ByNumber<T>(this IReadOnlyList<T> rows, Func<T, int> number, bool descending) =>
        [.. descending ? rows.OrderByDescending(number) : rows.OrderBy(number)];

    /// <summary>By a name, as it is read in Portuguese. Who has none comes last in both directions.</summary>
    public static IReadOnlyList<T> ByText<T>(this IReadOnlyList<T> rows, Func<T, string?> text, bool descending)
    {
        var named = rows.OrderBy(row => text(row) is null);
        return [.. descending ? named.ThenByDescending(text, Portuguese.ByName) : named.ThenBy(text, Portuguese.ByName)];
    }
}
