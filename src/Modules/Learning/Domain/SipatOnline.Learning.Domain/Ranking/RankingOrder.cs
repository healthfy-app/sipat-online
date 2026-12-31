using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Ranking;

/// <summary>Who is ahead in a ranking: people by their points, units and sectors by the points per person.</summary>
public static class RankingOrder
{
    /// <summary>The people in the order of the dispute: more points, then more stars, then who got there first.</summary>
    public static IReadOnlyList<RankingPlayer> Dispute(IEnumerable<RankingPlayer> players) =>
        [.. players.OrderByDescending(player => player.Points).ThenByDescending(player => player.Stars)
            .ThenBy(player => player.Reached).ThenBy(player => player.Name, Portuguese.ByName)];

    /// <summary>Who made points, each in their place. Without a point nobody is placed.</summary>
    public static IReadOnlyList<RankedPlayer> Rank(IEnumerable<RankingPlayer> players) =>
        [.. Dispute(players.Where(player => player.HasPlace)).Select((player, index) => new RankedPlayer(index + 1, player))];

    /// <summary>The units, by points per person; people without one are left out.</summary>
    public static IReadOnlyList<RankedGroup> RankUnits(IEnumerable<RankingPlayer> players, RankingBoard board) =>
        Place(players.Where(player => player.UnitId is Guid unit && board.Units.ContainsKey(unit))
            .GroupBy(player => player.UnitId!.Value)
            .Select(group => Group(group.Key, null, board.Units[group.Key], null, group)));

    /// <summary>The sectors, each inside its unit, by points per person; people without a sector are left out.</summary>
    public static IReadOnlyList<RankedGroup> RankSectors(IEnumerable<RankingPlayer> players, RankingBoard board) =>
        Place(players.Where(player => player.SectorId is Guid sector && board.Sectors.ContainsKey(sector))
            .GroupBy(player => (Unit: player.UnitId is Guid unit && board.Units.ContainsKey(unit) ? unit : (Guid?)null, Sector: player.SectorId!.Value))
            .Select(group => Group(group.Key.Unit, group.Key.Sector, board.Sectors[group.Key.Sector],
                group.Key.Unit is Guid unit ? board.Units[unit] : null, group)));

    private static RankedGroup Group(Guid? unitId, Guid? sectorId, string name, string? within, IEnumerable<RankingPlayer> people)
    {
        var members = people.ToArray();
        var points = members.Sum(player => player.Points);
        return new RankedGroup(0, unitId, sectorId, name, within, members.Length, members.Count(player => player.HasPlayed), points,
            (int)Math.Round((double)points / members.Length));
    }

    private static IReadOnlyList<RankedGroup> Place(IEnumerable<RankedGroup> groups) =>
        groups.OrderByDescending(group => group.Average).ThenByDescending(group => group.Players)
            .ThenBy(group => group.Name, Portuguese.ByName).ThenBy(group => group.Within, Portuguese.ByName)
            .Select((group, index) => group with { Position = index + 1 }).ToArray();
}
