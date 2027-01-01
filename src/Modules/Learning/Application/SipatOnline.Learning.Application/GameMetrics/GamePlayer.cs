using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>Somebody who finished a game: the best they made of it, and when they last did. Without a name, the account is gone.</summary>
public sealed record GamePlayer(Guid PersonId, string? Person, string? Login, string? Unit, string? Sector, int Stars, int Points, DateTimeOffset PlayedAt)
{
    public static ColumnOrder<GamePlayerColumn> Best { get; } = new(GamePlayerColumn.Points, true);
}
