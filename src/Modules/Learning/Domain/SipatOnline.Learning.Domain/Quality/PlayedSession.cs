namespace SipatOnline.Learning.Domain.Quality;

/// <summary>The playback a report is of: the video, the session it was played in, and when it started on the clock of the person's device.</summary>
public sealed record PlayedSession(Guid LessonId, Guid PlaybackSessionId, DateTimeOffset StartedAt, int TimezoneOffsetMinutes)
{
    private const int MaximumOffsetMinutes = 840;

    /// <summary>
    /// Whether a report that arrives <paramref name="now"/> can be of it: one of the last seven days, with five minutes to
    /// spare for a device whose clock runs ahead.
    /// </summary>
    internal bool CanBeToldAt(DateTimeOffset now) =>
        LessonId != Guid.Empty
        && PlaybackSessionId != Guid.Empty
        && StartedAt >= now.AddDays(-7)
        && StartedAt <= now.AddMinutes(5)
        && TimezoneOffsetMinutes is >= -MaximumOffsetMinutes and <= MaximumOffsetMinutes;
}
