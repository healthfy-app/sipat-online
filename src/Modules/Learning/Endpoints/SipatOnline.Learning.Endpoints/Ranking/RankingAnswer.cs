using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Learning.Endpoints.Ranking;

/// <summary>The answer of the participant's ranking, by what there is to see.</summary>
internal static class RankingAnswer
{
    public static Results<Ok<PeopleRankingResponse>, Ok<GroupRankingResponse>, Ok<ClosedRankingResponse>> Of(ParticipantRanking ranking) => ranking switch
    {
        PeopleRanking people => TypedResults.Ok(PeopleRankingResponse.From(people)),
        GroupRanking groups => TypedResults.Ok(GroupRankingResponse.From(groups)),
        _ => TypedResults.Ok(new ClosedRankingResponse(false))
    };
}
