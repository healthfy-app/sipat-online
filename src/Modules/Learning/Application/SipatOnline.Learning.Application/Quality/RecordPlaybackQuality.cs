using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>Keeps how a video of the participant's own played. The company and the person come from the session, never from the body.</summary>
public sealed class RecordPlaybackQuality(
    LearningActor actor,
    IDeliveredDays days,
    IPlaybackQualityStore store,
    TrainingWindow window,
    TimeProvider clock) : IUseCase<RecordPlaybackQualityCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RecordPlaybackQualityCommand command, CancellationToken cancellationToken)
    {
        var who = actor.Participant();
        if (!who.IsSuccess) return who.Error;
        var (participant, sent) = (who.Value, command.Report);

        var lesson = await days.FindLessonAsync(participant.Tenant, participant.Id, command.TrackId, sent.LessonId, cancellationToken);
        if (lesson is null) return LearningErrors.LessonNotFound;

        // a training that ended is out of the participant's reach: nothing of its videos is recorded any more
        if (lesson.EndsAt is { } endsAt && await window.RefuseUseAsync(endsAt, cancellationToken) is { } ended) return ended;
        if (lesson.IsBonus) return BonusLesson.Refused;

        var report = Report(sent);
        if (!report.IsSuccess) return report.Error;

        return await store.UpsertAsync(participant.Tenant.Value, participant.Id, report.Value, cancellationToken)
            ? Done.Success
            : PlaybackQualityReportErrors.Invalid;
    }

    private Result<PlaybackQualityReport> Report(PlaybackQualityRequest sent) =>
        TryParse<PlaybackDevice>(sent.Device, out var device) && TryParseOptional<PlaybackErrorKind>(sent.ErrorKind, out var errorKind)
            ? PlaybackQualityReport.Create(
                sent.Id,
                sent.LessonId,
                sent.PlaybackSessionId,
                sent.StartedAt,
                sent.TimezoneOffsetMinutes,
                sent.StartupMs,
                sent.NeverStarted,
                sent.StallCount,
                sent.StallMs,
                sent.WatchedMs,
                errorKind,
                sent.Quality,
                sent.QualitySwitches,
                sent.ConnectionType,
                sent.DownlinkMbps,
                device,
                clock.GetUtcNow(),
                sent.Delivery,
                sent.FallbackReason)
            : PlaybackQualityReportErrors.Invalid;

    private static bool TryParse<TEnum>(string? text, out TEnum value)
        where TEnum : struct, Enum =>
        Enum.TryParse(text, ignoreCase: true, out value) && Enum.IsDefined(value) && !IsNumeric(text);

    private static bool TryParseOptional<TEnum>(string? text, out TEnum? value)
        where TEnum : struct, Enum
    {
        value = null;
        if (text is null) return true;
        if (!TryParse<TEnum>(text, out var parsed)) return false;
        value = parsed;
        return true;
    }

    private static bool IsNumeric(string? text) =>
        text is { Length: > 0 } && (char.IsDigit(text[0]) || text[0] is '-' or '+');
}
