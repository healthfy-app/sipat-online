using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Learning.Endpoints.Ranking;

/// <summary>The ranking by unit or by sector.</summary>
public sealed record GroupRankingResponse(RankingHeadResponse Head, int Ranked, int Best, MyRankingGroupResponse? MyGroup, IReadOnlyList<RankingGroupResponse> Groups)
{
    public static GroupRankingResponse From(GroupRanking ranking) => new(
        RankingHeadResponse.From(ranking.Head),
        ranking.Ranked,
        ranking.Best,
        ranking.Mine is { } mine ? MyRankingGroupResponse.From(mine) : null,
        [.. ranking.Groups.Select(group => RankingGroupResponse.From(group, ranking.Mine))]);
}
