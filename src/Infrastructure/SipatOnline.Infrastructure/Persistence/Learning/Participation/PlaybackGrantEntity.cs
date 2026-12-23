namespace SipatOnline.Infrastructure.Persistence.Learning.Participation;

public sealed class PlaybackGrantEntity
{
    /// <summary>The playback session id handed to the browser.</summary>
    public Guid Id { get; set; }

    public Guid ParticipantId { get; set; }

    public Guid LessonId { get; set; }

    public Guid VideoId { get; set; }

    public long DurationMilliseconds { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public string WatchedRangesJson { get; set; } = "[]";
}
