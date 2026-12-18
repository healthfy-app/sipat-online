using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Application.Tracks;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Progress;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Api.Endpoints;

public static class LearningEndpoints
{
    public static IEndpointRouteBuilder MapLearningEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin")
            .WithTags("Learning administration")
            .RequireAuthorization("ManageCompany");

        var reports = endpoints.MapGroup("/api/admin")
            .WithTags("Learning reports")
            .RequireAuthorization("ManageUnits");

        reports.MapGet("/learning/tracks", async (
            IUseCase<CompanyTracksQuery, IReadOnlyList<LearningTrackSummary>> listTracks,
            CancellationToken cancellationToken) =>
        {
            var result = await listTracks.HandleAsync(new CompanyTracksQuery(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ErrorResults.Problem(result.Error);
        })
        .RequireAuthorization("ManageCompany")
        .WithName("ListTenantLearningTracks");

        reports.MapGet("/learning/participation", async (
            Guid? unitId,
            bool? unplaced,
            IUseCase<ParticipationQuery, IReadOnlyList<LearningParticipantProgress>> listParticipation,
            CancellationToken cancellationToken) =>
        {
            var result = await listParticipation.HandleAsync(
                new ParticipationQuery(SipatOnline.BuildingBlocks.Application.PeopleScope.Asked(unitId, unplaced)), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ErrorResults.Problem(result.Error);
        })
        .WithName("ListLearningParticipation");

        reports.MapGet("/learning/participants/{participantId:guid}/report", async (
            Guid participantId,
            IUseCase<ParticipantReportQuery, LearningParticipantReport> getReport,
            CancellationToken cancellationToken) =>
        {
            var result = await getReport.HandleAsync(new ParticipantReportQuery(participantId), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ErrorResults.Problem(result.Error);
        })
        .WithName("GetLearningParticipantReport");

        admin.MapGet("/learning/tracks/{trackId:guid}/draft", async (
            Guid trackId,
            IUseCase<TrackDraftQuery, LearningTrackDraft> getDraft,
            CancellationToken cancellationToken) =>
        {
            var result = await getDraft.HandleAsync(new TrackDraftQuery(trackId), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ToResponse(result.Value))
                : ErrorResults.Problem(result.Error);
        })
        .WithName("GetLearningTrackDraft");

        admin.MapPost("/sipats/{sipatEventId:guid}/tracks", async (
            Guid sipatEventId,
            CreateLearningTrackRequest request,
            HttpContext context,
            IUseCase<CreateTrackCommand, LearningTrack> createTrack,
            CancellationToken cancellationToken) =>
        {
            var result = await createTrack.HandleAsync(
                new CreateTrackCommand(sipatEventId, request.Title, request.Description), cancellationToken);
            return result.IsSuccess
                ? Results.Created(
                    $"/api/admin/learning/tracks/{result.Value.Id:D}",
                    ToResponse(result.Value))
                : ErrorResults.Problem(result.Error);
        })
        .RequirePlan(PlanFeature.Grid)
        .WithName("CreateLearningTrack");

        admin.MapPost("/learning/tracks/{trackId:guid}/lessons", async (
            Guid trackId,
            CreateLearningLessonRequest request,
            HttpContext context,
            IUseCase<AddLessonCommand, LearningLesson> addLesson,
            CancellationToken cancellationToken) =>
        {
            var result = await addLesson.HandleAsync(
                new AddLessonCommand(trackId, request.Title, request.Description, request.ProviderAssetReference, request.DurationMilliseconds),
                cancellationToken);
            return result.IsSuccess
                ? Results.Created(
                    $"/api/admin/learning/lessons/{result.Value.Id:D}",
                    ToResponse(result.Value))
                : ErrorResults.Problem(result.Error);
        })
        .RequirePlan(PlanFeature.Grid)
        .WithName("AddLearningLesson");

        admin.MapPost("/learning/tracks/{trackId:guid}/revisions", async (
            Guid trackId,
            HttpContext context,
            IUseCase<CreateTrackRevisionCommand, LearningTrackRevision> createRevision,
            CancellationToken cancellationToken) =>
        {
            var result = await createRevision.HandleAsync(new CreateTrackRevisionCommand(trackId), cancellationToken);
            return result.IsSuccess
                ? Results.Created(
                    $"/api/admin/learning/revisions/{result.Value.Id:D}",
                    ToResponse(result.Value))
                : ErrorResults.Problem(result.Error);
        })
        .RequirePlan(PlanFeature.Grid)
        .WithName("CreateLearningRevision");

        admin.MapPost("/learning/tracks/{trackId:guid}/publish", async (
            Guid trackId,
            HttpContext context,
            IUseCase<PublishTrackCommand, LearningTrackRevision> publish,
            CancellationToken cancellationToken) =>
        {
            var result = await publish.HandleAsync(new PublishTrackCommand(trackId), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ToResponse(result.Value))
                : ErrorResults.Problem(result.Error);
        })
        .RequirePlan(PlanFeature.Grid)
        .WithName("PublishLearningTrack");

        admin.MapPost("/learning/tracks/{trackId:guid}/assignments", async (
            Guid trackId,
            AssignLearningTrackRequest request,
            HttpContext context,
            IUseCase<AssignTrackCommand, LearningAssignment> assign,
            CancellationToken cancellationToken) =>
        {
            var result = await assign.HandleAsync(new AssignTrackCommand(trackId, request.ParticipantId), cancellationToken);
            return result.IsSuccess
                ? Results.Created(
                    $"/api/admin/learning/assignments/{result.Value.Id:D}",
                    ToResponse(result.Value))
                : ErrorResults.Problem(result.Error);
        })
        .RequirePlan(PlanFeature.Grid)
        .WithName("AssignLearningTrack");

        var participant = endpoints.MapGroup("/api/learning")
            .WithTags("Learning")
            .RequireAuthorization("ParticipateInLearning");

        participant.MapGet("/tracks", async (
            IUseCase<AssignedTracksQuery, IReadOnlyList<LearningTrackCard>> listTracks,
            SipatOnline.Infrastructure.Learning.AssignmentDelivery distribution,
            ITenantContext tenantContext,
            ICurrentActor actor,
            CancellationToken cancellationToken) =>
        {
            // someone who became a participant after a SIPAT went live (an admin, say) gets its days on the first visit
            if (tenantContext.CurrentTenantId is { IsEmpty: false } tenant && Guid.TryParse(actor.UserId, out var participantId))
            {
                await distribution.EnsureAssignmentsAsync(tenant.Value, [participantId], cancellationToken);
            }

            var result = await listTracks.HandleAsync(new AssignedTracksQuery(), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ErrorResults.Problem(result.Error);
        })
        .WithName("ListAssignedLearningTracks");

        // the participant's home in one answer: the days of every training and the videos of each, so the page asks once
        // instead of once for the list and once more for every day
        participant.MapGet("/home", async (
            IUseCase<AssignedTracksQuery, IReadOnlyList<LearningTrackCard>> listTracks,
            IUseCase<AssignedTrackQuery, LearningExperience> getTrack,
            SipatOnline.Infrastructure.Learning.AssignmentDelivery distribution,
            ITenantContext tenantContext,
            ICurrentActor actor,
            CancellationToken cancellationToken) =>
        {
            if (tenantContext.CurrentTenantId is { IsEmpty: false } tenant && Guid.TryParse(actor.UserId, out var participantId))
            {
                await distribution.EnsureAssignmentsAsync(tenant.Value, [participantId], cancellationToken);
            }

            var tracks = await listTracks.HandleAsync(new AssignedTracksQuery(), cancellationToken);
            if (!tracks.IsSuccess) return ErrorResults.Problem(tracks.Error);
            var experiences = new List<LearningExperience>(tracks.Value.Count);
            foreach (var track in tracks.Value.Take(100))
            {
                var experience = await getTrack.HandleAsync(new AssignedTrackQuery(track.Id), cancellationToken);
                if (experience.IsSuccess) experiences.Add(experience.Value);
            }

            return Results.Ok(new LearningHomeResponse(tracks.Value, experiences));
        })
        .WithName("GetLearningHome");

        participant.MapGet("/tracks/{trackId:guid}", async (
            Guid trackId,
            IUseCase<AssignedTrackQuery, LearningExperience> getTrack,
            CancellationToken cancellationToken) =>
        {
            var result = await getTrack.HandleAsync(new AssignedTrackQuery(trackId), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ErrorResults.Problem(result.Error);
        })
        .WithName("GetAssignedLearningTrack");

        participant.MapPost("/tracks/{trackId:guid}/lessons/{lessonId:guid}/playback", async (
            Guid trackId,
            Guid lessonId,
            HttpContext context,
            IUseCase<StartPlaybackCommand, PlaybackSession> startPlayback,
            CancellationToken cancellationToken) =>
        {
            var result = await startPlayback.HandleAsync(new StartPlaybackCommand(trackId, lessonId), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ErrorResults.Problem(result.Error);
        })
        .WithName("StartLearningPlayback");

        participant.MapPut("/tracks/{trackId:guid}/lessons/{lessonId:guid}/position", async (
            Guid trackId,
            Guid lessonId,
            SavePlaybackPositionRequest request,
            HttpContext context,
            IUseCase<SavePlaybackPositionCommand, LearningProgress> savePosition,
            CancellationToken cancellationToken) =>
        {
            var result = await savePosition.HandleAsync(
                new SavePlaybackPositionCommand(trackId, lessonId, request.PositionMilliseconds), cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : ErrorResults.Problem(result.Error);
        })
        .WithName("SaveLearningPlaybackPosition");

        participant.MapPost("/tracks/{trackId:guid}/lessons/{lessonId:guid}/ranges", async (
            Guid trackId,
            Guid lessonId,
            RecordPlaybackRangeRequest request,
            HttpContext context,
            IUseCase<RecordPlaybackRangeCommand, LearningProgress> recordRange,
            CancellationToken cancellationToken) =>
        {
            var result = await recordRange.HandleAsync(
                new RecordPlaybackRangeCommand(
                    trackId,
                    lessonId,
                    request.SessionId,
                    request.StartMilliseconds,
                    request.EndMilliseconds,
                    request.PositionMilliseconds),
                cancellationToken);
            return result.IsSuccess ? Results.Ok(ToResponse(result.Value)) : ErrorResults.Problem(result.Error);
        })
        .WithName("RecordLearningPlaybackRange");

        participant.MapPost("/tracks/{trackId:guid}/playback-quality", async (
            Guid trackId,
            PlaybackQualityRequest request,
            HttpContext context,
            PlaybackQualityService qualityService,
            CancellationToken cancellationToken) =>
        {
            var result = await qualityService.RecordAsync(trackId, request, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);
        })
        .WithName("RecordPlaybackQuality");

        return endpoints;
    }

    private static IResult ToProblem(DomainError error)
    {
        var statusCode = error.Code switch
        {
            "learning.forbidden" or "learning.actor_required" or SipatOnline.BuildingBlocks.Application.Plans.TrainingWindowErrors.EndedCode => StatusCodes.Status403Forbidden,
            "learning.track_not_found" or "learning.lesson_not_found" or
                "learning.sipat_not_found" or "learning.participant_not_found" => StatusCodes.Status404NotFound,
            "learning.assignment_exists" or "learning.track_not_published" or
                "learning.draft_not_found" or "learning.published_revision_not_found" or
                "learning.revision.immutable" or "learning.draft_exists" or
                BonusLesson.RefusedCode or DayOpening.ClosedCode => StatusCodes.Status409Conflict,
            "learning.evidence_invalid" => StatusCodes.Status400BadRequest,
            "learning.video_provider_unavailable" => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status400BadRequest
        };

        return Results.Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }


    private static LearningTrackResponse ToResponse(LearningTrack track) =>
        new(
            track.Id,
            track.TenantId.Value,
            track.SipatEventId,
            track.Title,
            track.Description,
            track.CurrentRevisionId,
            track.CreatedAt);

    private static LearningTrackDraftResponse ToResponse(LearningTrackDraft draft) =>
        new(
            draft.TrackId,
            draft.SipatEventId,
            draft.Title,
            draft.Description,
            draft.RevisionId,
            draft.RevisionNumber,
            draft.Lessons
                .Select(lesson => new LearningDraftLessonResponse(
                    lesson.Id,
                    lesson.Title,
                    lesson.Description,
                    lesson.ProviderAssetReference,
                    lesson.Position,
                    lesson.DurationMilliseconds))
                .ToArray());

    private static LearningLessonResponse ToResponse(LearningLesson lesson) =>
        new(
            lesson.Id,
            lesson.Title,
            lesson.Description,
            lesson.Position,
            lesson.DurationMilliseconds);

    private static LearningTrackRevisionResponse ToResponse(LearningTrackRevision revision) =>
        new(
            revision.Id,
            revision.TrackId,
            revision.RevisionNumber,
            revision.Status.ToString(),
            revision.Lessons.Count,
            revision.PublishedAt);

    private static LearningAssignmentResponse ToResponse(LearningAssignment assignment) =>
        new(
            assignment.Id,
            assignment.TrackId,
            assignment.ParticipantId,
            assignment.AssignedAt);

    private static LearningProgressResponse ToResponse(LearningProgress progress) =>
        new(
            progress.LessonId,
            progress.LastPlaybackPositionMilliseconds,
            progress.DurationMilliseconds,
            progress.WatchedPercentage,
            progress.IsCompleted,
            progress.FirstStartedAt,
            progress.LastAccessedAt,
            progress.CompletedAt);
}

public sealed record CreateLearningTrackRequest(string? Title, string? Description);

public sealed record CreateLearningLessonRequest(
    string? Title,
    string? Description,
    string? ProviderAssetReference,
    long DurationMilliseconds);

public sealed record AssignLearningTrackRequest(Guid ParticipantId);

public sealed record SavePlaybackPositionRequest(long PositionMilliseconds);

public sealed record RecordPlaybackRangeRequest(
    Guid SessionId,
    long StartMilliseconds,
    long EndMilliseconds,
    long PositionMilliseconds);

public sealed record LearningTrackResponse(
    Guid Id,
    Guid TenantId,
    Guid SipatEventId,
    string Title,
    string? Description,
    Guid? CurrentRevisionId,
    DateTimeOffset CreatedAt);

public sealed record LearningTrackDraftResponse(
    Guid TrackId,
    Guid SipatEventId,
    string Title,
    string? Description,
    Guid RevisionId,
    int RevisionNumber,
    IReadOnlyList<LearningDraftLessonResponse> Lessons);

public sealed record LearningDraftLessonResponse(
    Guid Id,
    string Title,
    string? Description,
    string ProviderAssetReference,
    int Position,
    long DurationMilliseconds);

public sealed record LearningLessonResponse(
    Guid Id,
    string Title,
    string? Description,
    int Position,
    long DurationMilliseconds);

public sealed record LearningTrackRevisionResponse(
    Guid Id,
    Guid TrackId,
    int RevisionNumber,
    string Status,
    int LessonCount,
    DateTimeOffset? PublishedAt);

public sealed record LearningAssignmentResponse(
    Guid Id,
    Guid TrackId,
    Guid ParticipantId,
    DateTimeOffset AssignedAt);

public sealed record LearningProgressResponse(
    Guid LessonId,
    long LastPlaybackPositionMilliseconds,
    long DurationMilliseconds,
    int WatchedPercentage,
    bool IsCompleted,
    DateTimeOffset FirstStartedAt,
    DateTimeOffset LastAccessedAt,
    DateTimeOffset? CompletedAt);

/// <summary>The participant's home: every day assigned, and each one with its videos and the progress in them.</summary>
public sealed record LearningHomeResponse(IReadOnlyList<LearningTrackCard> Tracks, IReadOnlyList<LearningExperience> Experiences);
