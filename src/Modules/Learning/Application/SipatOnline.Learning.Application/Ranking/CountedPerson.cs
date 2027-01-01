using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>Somebody a number of the ranking counts, with what they made in the games that count.</summary>
public sealed record CountedPerson(Guid PersonId, string Person, string? Unit, string? Sector, int Games, int Stars, int Points)
{
    public static CountedPerson Of(RankingPlayer player, RankingBoard board) =>
        new(player.Id, player.Name, board.UnitName(player.UnitId), board.SectorName(player.SectorId), player.Games, player.Stars, player.Points);
}
