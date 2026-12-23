using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Tracks;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Endpoints.Tracks;

/// <summary>The old way of making a day by day, a video at a time: its draft, its videos, its revisions and who has it.</summary>
public static class TrackEndpoints
{
    public static IEndpointRouteBuilder MapTrackEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin")
            .WithTags("Learning administration")
            .RequireAuthorization("ManageCompany");

        admin.MapGet("/learning/tracks/{trackId:guid}/draft", async (
                Guid trackId, IUseCase<TrackDraftQuery, LearningTrackDraft> getDraft, CancellationToken cancellationToken) =>
            (await getDraft.HandleAsync(new TrackDraftQuery(trackId), cancellationToken))
                .ToHttp(draft => Results.Ok(LearningTrackDraftResponse.From(draft))))
            .WithName("GetLearningTrackDraft");

        admin.MapPost("/sipats/{sipatEventId:guid}/tracks", async (
                Guid sipatEventId,
                CreateLearningTrackRequest request,
                IUseCase<CreateTrackCommand, LearningTrack> createTrack,
                CancellationToken cancellationToken) =>
            (await createTrack.HandleAsync(new CreateTrackCommand(sipatEventId, request.Title, request.Description), cancellationToken))
                .ToHttp(track => Results.Created($"/api/admin/learning/tracks/{track.Id:D}", LearningTrackResponse.From(track))))
            .RequirePlan(PlanFeature.Grid)
            .WithName("CreateLearningTrack");

        admin.MapPost("/learning/tracks/{trackId:guid}/lessons", async (
                Guid trackId,
                CreateLearningLessonRequest request,
                IUseCase<AddLessonCommand, LearningLesson> addLesson,
                CancellationToken cancellationToken) =>
            (await addLesson.HandleAsync(
                    new AddLessonCommand(trackId, request.Title, request.Description, request.ProviderAssetReference, request.DurationMilliseconds),
                    cancellationToken))
                .ToHttp(lesson => Results.Created($"/api/admin/learning/lessons/{lesson.Id:D}", LearningLessonResponse.From(lesson))))
            .RequirePlan(PlanFeature.Grid)
            .WithName("AddLearningLesson");

        admin.MapPost("/learning/tracks/{trackId:guid}/revisions", async (
                Guid trackId, IUseCase<CreateTrackRevisionCommand, LearningTrackRevision> createRevision, CancellationToken cancellationToken) =>
            (await createRevision.HandleAsync(new CreateTrackRevisionCommand(trackId), cancellationToken))
                .ToHttp(revision => Results.Created($"/api/admin/learning/revisions/{revision.Id:D}", LearningTrackRevisionResponse.From(revision))))
            .RequirePlan(PlanFeature.Grid)
            .WithName("CreateLearningRevision");

        admin.MapPost("/learning/tracks/{trackId:guid}/publish", async (
                Guid trackId, IUseCase<PublishTrackCommand, LearningTrackRevision> publish, CancellationToken cancellationToken) =>
            (await publish.HandleAsync(new PublishTrackCommand(trackId), cancellationToken))
                .ToHttp(revision => Results.Ok(LearningTrackRevisionResponse.From(revision))))
            .RequirePlan(PlanFeature.Grid)
            .WithName("PublishLearningTrack");

        admin.MapPost("/learning/tracks/{trackId:guid}/assignments", async (
                Guid trackId,
                AssignLearningTrackRequest request,
                IUseCase<AssignTrackCommand, LearningAssignment> assign,
                CancellationToken cancellationToken) =>
            (await assign.HandleAsync(new AssignTrackCommand(trackId, request.ParticipantId), cancellationToken))
                .ToHttp(assignment => Results.Created($"/api/admin/learning/assignments/{assignment.Id:D}", LearningAssignmentResponse.From(assignment))))
            .RequirePlan(PlanFeature.Grid)
            .WithName("AssignLearningTrack");

        return endpoints;
    }
}
