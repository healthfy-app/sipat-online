namespace SipatOnline.Infrastructure.Persistence.Learning.Participation;

public sealed class LearningProgressEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid ParticipantId { get; set; }

    public Guid TrackId { get; set; }

    public Guid RevisionId { get; set; }

    public Guid LessonId { get; set; }

    public long DurationMilliseconds { get; set; }

    public int CompletionThresholdPercent { get; set; }

    public long LastPlaybackPositionMilliseconds { get; set; }

    public string WatchedRangesJson { get; set; } = "[]";

    public DateTimeOffset FirstStartedAt { get; set; }

    public DateTimeOffset LastAccessedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }
}
