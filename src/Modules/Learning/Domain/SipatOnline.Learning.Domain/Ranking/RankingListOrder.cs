using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Ranking;

/// <summary>The people of the ranking in the order of a column of a list. The dispute decides a draw of any of them.</summary>
public static class RankingListOrder
{
    /// <summary>The list's own order: the dispute's.</summary>
    public static ColumnOrder<RankingPeopleColumn> ByPosition { get; } = new(RankingPeopleColumn.Position, false);

    /// <param name="disputing">The items of the list, already in the order of the dispute.</param>
    /// <param name="who">Whose each item is.</param>
    public static IReadOnlyList<T> Put<T>(IReadOnlyList<T> disputing, Func<T, RankingPlayer> who, RankingBoard board, ColumnOrder<RankingPeopleColumn> order)
    {
        var down = order.Descending;
        return order.Column switch
        {
            RankingPeopleColumn.Name => ByText(player => player.Name),
            RankingPeopleColumn.Unit => ByText(player => board.UnitName(player.UnitId)),
            RankingPeopleColumn.Sector => ByText(player => board.SectorName(player.SectorId)),
            RankingPeopleColumn.Games => ByNumber(player => player.Games),
            RankingPeopleColumn.Stars => ByNumber(player => player.Stars),
            RankingPeopleColumn.Points => ByNumber(player => player.Points),
            _ => down ? [.. disputing.Reverse()] : disputing,
        };

        // both sorts leave the ones that draw as they came: in the order of the dispute
        IReadOnlyList<T> ByNumber(Func<RankingPlayer, int> number) =>
            [.. down ? disputing.OrderByDescending(item => number(who(item))) : disputing.OrderBy(item => number(who(item)))];

        // who has no unit or sector comes last in both directions
        IReadOnlyList<T> ByText(Func<RankingPlayer, string?> text)
        {
            var named = disputing.OrderBy(item => text(who(item)) is null);
            return [.. down
                ? named.ThenByDescending(item => text(who(item)), StringComparer.OrdinalIgnoreCase)
                : named.ThenBy(item => text(who(item)), StringComparer.OrdinalIgnoreCase)];
        }
    }
}
