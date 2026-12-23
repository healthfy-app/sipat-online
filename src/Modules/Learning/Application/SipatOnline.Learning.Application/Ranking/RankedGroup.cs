namespace SipatOnline.Learning.Application.Ranking;

/// <summary>
/// A unit, or a sector of a unit, in a ranking: placed by the points per person, counting everyone in it, played or not.
/// A sector's name is one for the whole company, so the team that disputes is the sector inside its unit
/// (<paramref name="Within"/>: that unit's name); in a company with no units it is the sector alone.
/// </summary>
public sealed record RankedGroup(int Position, Guid? UnitId, Guid? SectorId, string Name, string? Within, int Members, int Players, int Points, int Average)
{
    /// <summary>Whether this person is of it.</summary>
    public bool Has(RankingPlayer player, RankingBoard board) =>
        UnitId == board.UnitOf(player) && (SectorId is null || SectorId == player.SectorId);
}
