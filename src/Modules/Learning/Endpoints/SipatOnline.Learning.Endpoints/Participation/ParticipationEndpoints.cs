using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Endpoints.Participation;

/// <summary>The participant's days: what they have, the video they start and how far they got in it.</summary>
public static class ParticipationEndpoints
{
    public static IEndpointRouteBuilder MapParticipationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var participant = endpoints.MapGroup("/api/learning")
            .WithTags("Learning")
            .RequireAuthorization("ParticipateInLearning")
            .WhenCompanyCloses(StillAnswers.NoOne);

        participant.MapGet("/tracks", async (
                IUseCase<AssignedTracksQuery, IReadOnlyList<LearningTrackCard>> listTracks, CancellationToken cancellationToken) =>
            (await listTracks.HandleAsync(new AssignedTracksQuery(), cancellationToken)).ToHttp(tracks => TypedResults.Ok(tracks)))
            .WithName("ListAssignedLearningTracks");

        // the participant's home in one answer: the days of every training and the videos of each, so the page asks once
        // instead of once for the list and once more for every day
        participant.MapGet("/home", async (IUseCase<LearningHomeQuery, LearningHome> getHome, CancellationToken cancellationToken) =>
            (await getHome.HandleAsync(new LearningHomeQuery(), cancellationToken))
                .ToHttp(home => TypedResults.Ok(new LearningHomeResponse(home.Tracks, home.Experiences))))
            .WithName("GetLearningHome");

        participant.MapGet("/tracks/{trackId:guid}", async (
                Guid trackId, IUseCase<AssignedTrackQuery, LearningExperience> getTrack, CancellationToken cancellationToken) =>
            (await getTrack.HandleAsync(new AssignedTrackQuery(trackId), cancellationToken)).ToHttp(track => TypedResults.Ok(track)))
            .WithName("GetAssignedLearningTrack");

        participant.MapPost("/tracks/{trackId:guid}/lessons/{lessonId:guid}/playback", async (
                Guid trackId, Guid lessonId, IUseCase<StartPlaybackCommand, PlaybackSession> startPlayback, CancellationToken cancellationToken) =>
            (await startPlayback.HandleAsync(new StartPlaybackCommand(trackId, lessonId), cancellationToken)).ToHttp(session => TypedResults.Ok(session)))
            .WithName("StartLearningPlayback");

        participant.MapPut("/tracks/{trackId:guid}/lessons/{lessonId:guid}/position", async (
                Guid trackId,
                Guid lessonId,
                SavePlaybackPositionRequest request,
                IUseCase<SavePlaybackPositionCommand, LearningProgress> savePosition,
                CancellationToken cancellationToken) =>
            (await savePosition.HandleAsync(new SavePlaybackPositionCommand(trackId, lessonId, request.PositionMilliseconds), cancellationToken))
                .ToHttp(progress => TypedResults.Ok(LearningProgressResponse.From(progress))))
            .WithName("SaveLearningPlaybackPosition");

        participant.MapPost("/tracks/{trackId:guid}/lessons/{lessonId:guid}/ranges", async (
                Guid trackId,
                Guid lessonId,
                RecordPlaybackRangeRequest request,
                IUseCase<RecordPlaybackRangeCommand, LearningProgress> recordRange,
                CancellationToken cancellationToken) =>
            (await recordRange.HandleAsync(
                    new RecordPlaybackRangeCommand(
                        trackId, lessonId, request.SessionId, request.StartMilliseconds, request.EndMilliseconds, request.PositionMilliseconds),
                    cancellationToken))
                .ToHttp(progress => TypedResults.Ok(LearningProgressResponse.From(progress))))
            .WithName("RecordLearningPlaybackRange");

        return endpoints;
    }
}
