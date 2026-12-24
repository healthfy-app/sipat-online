using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Learning.Endpoints.Ranking;

/// <summary>The ranking by people.</summary>
public sealed record PeopleRankingResponse(RankingHeadResponse Head, int Ranked, int Participants, RankingCard? Me, IReadOnlyList<ShownPlayer> People)
{
    public static PeopleRankingResponse From(PeopleRanking ranking) =>
        new(RankingHeadResponse.From(ranking.Head), ranking.Ranked, ranking.Participants, ranking.Me, ranking.People);
}
