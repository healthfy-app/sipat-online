using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>
/// Keeps how a video of the participant's own played, of one they can watch now. The company and the person come from the
/// session, never from the body.
/// </summary>
public sealed class RecordPlaybackQuality(AssignedLessons lessons, IPlaybackQualityStore store, TimeProvider clock)
    : IUseCase<RecordPlaybackQualityCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RecordPlaybackQualityCommand command, CancellationToken cancellationToken)
    {
        var lesson = await lessons.FindAsync(command.TrackId, command.Report.LessonId, cancellationToken);
        if (!lesson.IsSuccess) return lesson.Error;

        var report = Report(command.Report);
        if (!report.IsSuccess) return report.Error;

        var (participantId, tenant) = lesson.Value.Participant;
        return await store.UpsertAsync(tenant.Value, participantId, report.Value, cancellationToken)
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
