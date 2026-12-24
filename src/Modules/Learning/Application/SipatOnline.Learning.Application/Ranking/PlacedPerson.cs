using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>A person of the ranking as who administrates the company sees them.</summary>
public sealed record PlacedPerson(int Position, Guid Id, string Name, string? Unit, string? Sector, int Games, int Stars, int Points)
{
    public static PlacedPerson Of(RankedPlayer placed, RankingBoard board)
    {
        var player = placed.Player;
        return new PlacedPerson(placed.Position, player.Id, player.Name, board.UnitName(player.UnitId), board.SectorName(player.SectorId),
            player.Games, player.Stars, player.Points);
    }
}
