using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Observation;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Endpoints.Activities;
using SipatOnline.Learning.Endpoints.Participation;

namespace SipatOnline.Learning.Endpoints.Observation;

/// <summary>
/// The participants' pages of a company, for the operation to look at: the answers of <c>/api/learning</c>, of nobody in
/// particular. There is nothing here to send, so whatever is done in those pages stays in them.
/// </summary>
public static class ObservationEndpoints
{
    public static IEndpointRouteBuilder MapObservationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var observed = endpoints.MapGroup("/api/admin/observation")
            .RequireAuthorization("ManagePlatform")
            .WithTags("Observation");

        observed.MapGet("/home", async (IUseCase<ObservedHomeQuery, LearningHome> getHome, CancellationToken cancellationToken) =>
            (await getHome.HandleAsync(new ObservedHomeQuery(), cancellationToken))
                .ToHttp(home => TypedResults.Ok(new LearningHomeResponse(home.Tracks, home.Experiences))));

        observed.MapGet("/tracks/{trackId:guid}", async (
                Guid trackId, IUseCase<ObservedDayQuery, LearningExperience> getDay, CancellationToken cancellationToken) =>
            (await getDay.HandleAsync(new ObservedDayQuery(trackId), cancellationToken)).ToHttp(day => TypedResults.Ok(day)));

        observed.MapGet("/tracks/{trackId:guid}/activities", async (
                Guid trackId, IUseCase<ObservedGamesQuery, LearningActivities> getGames, CancellationToken cancellationToken) =>
            (await getGames.HandleAsync(new ObservedGamesQuery(trackId), cancellationToken))
                .ToHttp(games => TypedResults.Ok(DayActivitiesResponse.From(games))));

        // a participant starts a video, and that opens a session; who only looks asks for it
        observed.MapGet("/tracks/{trackId:guid}/lessons/{lessonId:guid}/playback", async (
                Guid trackId, Guid lessonId, IUseCase<ObservedVideoQuery, VideoMedia> getVideo, CancellationToken cancellationToken) =>
            (await getVideo.HandleAsync(new ObservedVideoQuery(trackId, lessonId), cancellationToken)).ToHttp(video => TypedResults.Ok(video)));

        return endpoints;
    }
}
