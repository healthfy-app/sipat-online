using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Learning.Endpoints.Ranking;

/// <summary>The unit, or the sector, of who is looking.</summary>
public sealed record MyRankingGroupResponse(int Position, string Name, string? Within, int Members, int Players, int Average)
{
    public static MyRankingGroupResponse From(RankedGroup group) =>
        new(group.Position, group.Name, group.Within, group.Members, group.Players, group.Average);
}
