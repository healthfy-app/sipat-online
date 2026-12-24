using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Endpoints.Activities;

/// <summary>The games of a participant's day: what there is to play, what they made of each, and whether they liked it.</summary>
public static class ActivityEndpoints
{
    public static IEndpointRouteBuilder MapActivityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var day = endpoints.MapGroup("/api/learning/tracks/{trackId:guid}")
            .RequireAuthorization("ParticipateInLearning")
            .WithTags("Learning activities")
            .WhenCompanyCloses(StillAnswers.NoOne);

        day.MapGet("/activities", async (
                Guid trackId, IUseCase<DayActivitiesQuery, LearningActivities> getActivities, CancellationToken cancellationToken) =>
            (await getActivities.HandleAsync(new DayActivitiesQuery(trackId), cancellationToken))
                .ToHttp(activities => TypedResults.Ok(DayActivitiesResponse.From(activities))));

        day.MapPut("/activities/{activityId}/outcome", async (
                Guid trackId,
                string activityId,
                ActivityOutcomeRequest request,
                IUseCase<SaveActivityOutcomeCommand, Done> saveOutcome,
                CancellationToken cancellationToken) =>
            (await saveOutcome.HandleAsync(request.On(trackId, activityId), cancellationToken))
                .ToHttp(_ => TypedResults.Ok(new ActivitySavedResponse(true))));

        // what the participant says of the game on its result screen: liked it, did not, or took it back
        day.MapPut("/activities/{activityId}/reaction", async (
                Guid trackId,
                string activityId,
                ActivityReactionRequest request,
                IUseCase<SaveActivityReactionCommand, Done> saveReaction,
                CancellationToken cancellationToken) =>
            (await saveReaction.HandleAsync(new SaveActivityReactionCommand(trackId, activityId, request.Liked, request.GameId), cancellationToken))
                .ToHttp(_ => TypedResults.Ok(new ActivitySavedResponse(true))));

        return endpoints;
    }
}
