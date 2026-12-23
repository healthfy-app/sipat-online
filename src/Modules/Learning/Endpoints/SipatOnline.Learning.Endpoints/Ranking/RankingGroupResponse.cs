using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Learning.Endpoints.Ranking;

/// <summary>A unit, or a sector, of the list. The points of all its people are not told to a participant, only the points per person.</summary>
public sealed record RankingGroupResponse(int Position, string Name, string? Within, int Members, int Players, int Average, bool IsMine)
{
    public static RankingGroupResponse From(RankedGroup group, RankedGroup? mine) =>
        new(group.Position, group.Name, group.Within, group.Members, group.Players, group.Average, group.Position == mine?.Position);
}
