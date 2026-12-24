using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Endpoints.Quality;

/// <summary>Body of the quality summary. Names follow the JSON the browser sends; tenant and participant never come from it.</summary>
public sealed record PlaybackQualityRequest(
    Guid Id,
    Guid LessonId,
    Guid PlaybackSessionId,
    DateTimeOffset StartedAt,
    int TimezoneOffsetMinutes,
    long? StartupMs,
    bool NeverStarted,
    int StallCount,
    long StallMs,
    long WatchedMs,
    string? ErrorKind,
    string Quality,
    int QualitySwitches,
    string? ConnectionType,
    double? DownlinkMbps,
    string Device,
    string? Delivery = null,
    string? FallbackReason = null)
{
    /// <summary>What it says of the video of this day; refused when the device or the error is not one there is.</summary>
    internal Result<RecordPlaybackQualityCommand> OfDay(Guid trackId)
    {
        var errorKind = Choice.Of<PlaybackErrorKind>(ErrorKind);
        if (Choice.Of<PlaybackDevice>(Device) is not { } device || (ErrorKind is not null && errorKind is null)) return PlaybackQualityReportErrors.Invalid;

        return Result<RecordPlaybackQualityCommand>.Success(new RecordPlaybackQualityCommand(
            trackId, Id,
            new PlayedSession(LessonId, PlaybackSessionId, StartedAt, TimezoneOffsetMinutes),
            new PlaybackFlow(StartupMs, NeverStarted, StallCount, StallMs, WatchedMs, errorKind),
            new PlaybackPicture(Quality, QualitySwitches),
            new PlaybackViewer(device, ConnectionType, DownlinkMbps),
            new PlaybackDelivery(Delivery, FallbackReason)));
    }
}
