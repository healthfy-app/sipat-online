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
            RankingPeopleColumn.Name => disputing.ByText(item => who(item).Name, down),
            RankingPeopleColumn.Unit => disputing.ByText(item => board.UnitName(who(item).UnitId), down),
            RankingPeopleColumn.Sector => disputing.ByText(item => board.SectorName(who(item).SectorId), down),
            RankingPeopleColumn.Games => disputing.ByNumber(item => who(item).Games, down),
            RankingPeopleColumn.Stars => disputing.ByNumber(item => who(item).Stars, down),
            RankingPeopleColumn.Points => disputing.ByNumber(item => who(item).Points, down),
            _ => down ? [.. disputing.Reverse()] : disputing,
        };
    }
}
