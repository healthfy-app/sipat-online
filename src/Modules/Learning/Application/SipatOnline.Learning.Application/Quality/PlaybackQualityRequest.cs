namespace SipatOnline.Learning.Application.Quality;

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
    string? FallbackReason = null);
