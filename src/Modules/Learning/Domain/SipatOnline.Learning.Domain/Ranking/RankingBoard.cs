using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Ranking;

/// <summary>Every participant of one company in one period, already in order, with the names of its units and sectors.</summary>
public sealed record RankingBoard(IReadOnlyList<RankingPlayer> Players, IReadOnlyDictionary<Guid, string> Units,
    IReadOnlyDictionary<Guid, string> Sectors, IReadOnlyList<RankedPlayer> Ranked)
{
    public static RankingBoard Of(IReadOnlyList<RankingPlayer> players, IReadOnlyDictionary<Guid, string> units, IReadOnlyDictionary<Guid, string> sectors) =>
        new(players, units, sectors, RankingOrder.Rank(players));

    /// <summary>The people of these units and of this sector (none: of any), played or not.</summary>
    public IReadOnlyList<RankingPlayer> Within(PeopleScope scope, Guid? sectorId = null) =>
        [.. Players.Where(player => scope.Includes(player.UnitId) && (sectorId is null || player.SectorId == sectorId))];

    /// <summary>The unit of this person; none when they have none, or one that is no longer there.</summary>
    public Guid? UnitOf(RankingPlayer player) => player.UnitId is { } unit && Units.ContainsKey(unit) ? unit : null;

    public string? UnitName(Guid? unitId) => unitId is { } unit ? Units.GetValueOrDefault(unit) : null;

    public string? SectorName(Guid? sectorId) => sectorId is { } sector ? Sectors.GetValueOrDefault(sector) : null;
}
