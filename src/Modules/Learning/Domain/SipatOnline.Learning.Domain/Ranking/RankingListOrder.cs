using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Ranking;

/// <summary>The people of the ranking in the order of a column of the list. Each keeps the place the dispute gave them.</summary>
public static class RankingListOrder
{
    /// <summary>The list's own order: the dispute's.</summary>
    public static ColumnOrder<RankingPeopleColumn> ByPosition { get; } = new(RankingPeopleColumn.Position, false);

    public static IReadOnlyList<RankedPlayer> Put(IReadOnlyList<RankedPlayer> ranked, RankingBoard board, ColumnOrder<RankingPeopleColumn> order)
    {
        if (order == ByPosition) return ranked;
        var down = order.Descending;
        var sorted = order.Column switch
        {
            RankingPeopleColumn.Name => ByText(ranked, item => item.Player.Name, down),
            RankingPeopleColumn.Unit => ByText(ranked, item => board.UnitName(item.Player.UnitId), down),
            RankingPeopleColumn.Sector => ByText(ranked, item => board.SectorName(item.Player.SectorId), down),
            RankingPeopleColumn.Games => ByNumber(ranked, item => item.Player.Games, down),
            RankingPeopleColumn.Stars => ByNumber(ranked, item => item.Player.Stars, down),
            RankingPeopleColumn.Points => ByNumber(ranked, item => item.Player.Points, down),
            _ => ByNumber(ranked, item => item.Position, down),
        };
        // the place in the dispute decides a draw of any column
        return [.. sorted.ThenBy(item => item.Position)];
    }

    private static IOrderedEnumerable<RankedPlayer> ByNumber(IReadOnlyList<RankedPlayer> ranked, Func<RankedPlayer, int> number, bool down) =>
        down ? ranked.OrderByDescending(number) : ranked.OrderBy(number);

    /// <summary>Who has no unit or sector comes last in both directions.</summary>
    private static IOrderedEnumerable<RankedPlayer> ByText(IReadOnlyList<RankedPlayer> ranked, Func<RankedPlayer, string?> text, bool down)
    {
        var named = ranked.OrderBy(item => text(item) is null);
        return down ? named.ThenByDescending(text, StringComparer.OrdinalIgnoreCase) : named.ThenBy(text, StringComparer.OrdinalIgnoreCase);
    }
}
