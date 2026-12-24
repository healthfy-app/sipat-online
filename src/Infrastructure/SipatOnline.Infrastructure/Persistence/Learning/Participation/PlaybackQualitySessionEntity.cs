namespace SipatOnline.Infrastructure.Persistence.Learning.Participation;

public sealed class PlaybackQualitySessionEntity
{
    /// <summary>Id chosen by the browser; sending it again replaces the values.</summary>
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid ParticipantId { get; set; }

    public Guid TrackId { get; set; }

    public Guid SipatEventId { get; set; }

    public int? DayPosition { get; set; }

    public Guid LessonId { get; set; }

    /// <summary>Catalog video of the lesson; null when the reference is not a catalog one.</summary>
    public Guid? VideoId { get; set; }

    public Guid PlaybackSessionId { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public int TimezoneOffsetMinutes { get; set; }

    public long? StartupMilliseconds { get; set; }

    public bool NeverStarted { get; set; }

    public int StallCount { get; set; }

    public long StallMilliseconds { get; set; }

    public long WatchedMilliseconds { get; set; }

    public string? ErrorKind { get; set; }

    public string Quality { get; set; } = string.Empty;

    public int QualitySwitches { get; set; }

    public string? ConnectionType { get; set; }

    public double? DownlinkMbps { get; set; }

    public string Device { get; set; } = string.Empty;

    /// <summary>"storage" or "server": the way the file was coming. Null for a report from before this was measured.</summary>
    public string? Delivery { get; set; }

    /// <summary>Why the server was needed ("probe", "error", "timeout", "stall"); null when it never was.</summary>
    public string? FallbackReason { get; set; }

    public DateTimeOffset ReceivedAt { get; set; }
}
