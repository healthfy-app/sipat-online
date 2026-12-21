using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// Every group of routes of the API that answers a refusal with another status than its kind says, in one place. Each
/// table is the answer those routes always gave, code by code; whatever a table does not name is a bad request. A new
/// route answers by the kind (<see cref="ErrorResults.Problem(DomainError)"/>) and adds nothing here.
/// </summary>
public static class RouteErrorStatuses
{
    private const int BadRequest = StatusCodes.Status400BadRequest;
    private const int Forbidden = StatusCodes.Status403Forbidden;
    private const int NotFound = StatusCodes.Status404NotFound;
    private const int Conflict = StatusCodes.Status409Conflict;
    private const int Unavailable = StatusCodes.Status503ServiceUnavailable;

    /// <summary>The operation's catalog and the video editor (<see cref="PlatformCourseCatalogEndpoints"/>).</summary>
    public static ErrorStatuses Catalog { get; } = ErrorStatuses.BadRequestOtherwise
        .Codes(Forbidden, "learning.platform_course.forbidden")
        .Codes(NotFound,
            "learning.platform_course.not_found",
            "learning.game_module.not_found",
            "learning.program.not_found",
            "learning.program.video_not_found",
            "learning.program.game_not_found",
            "learning.platform_course.cover_not_found",
            "learning.platform_course.video_not_found",
            "learning.platform_course.upload_not_found")
        .Codes(Unavailable, "learning.platform_course.storage_unconfigured", "learning.platform_course.video_file_missing")
        .Codes(BadRequest, "learning.platform_course.actor_required")
        .Codes(Conflict,
            "learning.platform_course.video_in_use",
            "learning.catalog.external_no_checkpoints",
            "learning.platform_course.video_processing",
            "learning.platform_course.video_failed",
            "learning.platform_course.upload_already_completed");

    /// <summary>The participant's trainings and the reports (<see cref="LearningEndpoints"/>).</summary>
    public static ErrorStatuses Learning { get; } = ErrorStatuses.BadRequestOtherwise
        .Codes(Forbidden, "learning.forbidden", "learning.actor_required", TrainingWindowErrors.EndedCode)
        .Codes(NotFound, "learning.track_not_found", "learning.lesson_not_found", "learning.sipat_not_found", "learning.participant_not_found")
        .Codes(Conflict,
            "learning.assignment_exists",
            "learning.track_not_published",
            "learning.draft_not_found",
            "learning.published_revision_not_found",
            "learning.revision.immutable",
            "learning.draft_exists",
            BonusLesson.RefusedCode,
            DayOpening.ClosedCode)
        .Codes(BadRequest, "learning.evidence_invalid")
        .Codes(Unavailable, "learning.video_provider_unavailable");

    /// <summary>Games, certificates and what the participant does in a training (<see cref="LearningEngagementEndpoints"/>).</summary>
    public static ErrorStatuses LearningEngagement { get; } = ErrorStatuses.BadRequestOtherwise
        .EndingWith("_not_found", NotFound)
        .When(error => error.Code.EndsWith("forbidden", StringComparison.Ordinal) || error.Kind == ErrorKind.Forbidden, Forbidden)
        .Codes(Conflict,
            "learning.certificate_pending",
            "learning.certificate_logo_pending",
            "learning.certificate_busy",
            "learning.activity.stale",
            DayOpening.ClosedCode);

    /// <summary>The videos of a lesson (<see cref="LessonMediaEndpoints"/>).</summary>
    public static ErrorStatuses LessonMedia { get; } = ErrorStatuses.BadRequestOtherwise
        .Codes(Forbidden, "learning.forbidden")
        .Codes(NotFound, "learning.lesson_not_found");

    /// <summary>The accounts the operation makes in a company (<see cref="PlatformEndpoints"/>).</summary>
    public static ErrorStatuses Platform { get; } = ErrorStatuses.BadRequestOtherwise
        .Codes(Forbidden, "identity.platform_user.forbidden")
        .Codes(NotFound, "platform.user.tenant_not_found")
        .Codes(BadRequest, "identity.platform_user.actor_required")
        .Codes(Conflict, "platform.user.tenant_inactive", "identity.login_identifier.duplicate", "identity.admin.last", PeopleLimit.ErrorCode);

    /// <summary>The quality of the videos played (<see cref="PlaybackQualityDashboardEndpoints"/>).</summary>
    public static ErrorStatuses PlaybackQuality { get; } = ErrorStatuses.BadRequestOtherwise
        .EndingWith(".forbidden", Forbidden)
        .EndingWith("_not_found", NotFound);

    /// <summary>The days of a training and the way it goes live (<see cref="SipatPlanEndpoints"/>).</summary>
    public static ErrorStatuses SipatPlan { get; } = ErrorStatuses.BadRequestOtherwise
        .Codes(NotFound, "sipat.not_found")
        .Codes(Conflict, "sipat.already_published", "sipat.cancelled", "sipat.delivered", TrainingWindowErrors.AfterAccessCode)
        .Codes(Forbidden, "sipat.week.forbidden", "sipat.forbidden", TrainingWindowErrors.EndedCode);

    /// <summary>Who a training is for (<see cref="TrainingAudienceEndpoints"/>).</summary>
    public static ErrorStatuses TrainingAudience { get; } = ErrorStatuses.BadRequestOtherwise
        .Codes(NotFound, "sipat.not_found")
        .Codes(Forbidden, "sipat.forbidden", "sipat.audience.reach", TrainingWindowErrors.EndedCode);
}
