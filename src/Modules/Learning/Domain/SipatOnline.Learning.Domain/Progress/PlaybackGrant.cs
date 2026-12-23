namespace SipatOnline.Learning.Domain.Progress;

/// <summary>
/// The right to count what someone watches of a video, opened when it starts to play. The stretches accepted stay in it, so
/// together they never add up to more than the time that has passed allows.
/// </summary>
public sealed class PlaybackGrant
{
    private PlaybackGrant(
        Guid id, Guid participantId, Guid lessonId, Guid videoId, long durationMilliseconds, DateTimeOffset startedAt, DateTimeOffset expiresAt,
        IReadOnlyList<WatchedRange> watchedRanges)
    {
        Id = id;
        ParticipantId = participantId;
        LessonId = lessonId;
        VideoId = videoId;
        DurationMilliseconds = durationMilliseconds;
        StartedAt = startedAt;
        ExpiresAt = expiresAt;
        WatchedRanges = watchedRanges;
    }

    /// <summary>The playback session the browser is given.</summary>
    public Guid Id { get; }

    public Guid ParticipantId { get; }

    public Guid LessonId { get; }

    public Guid VideoId { get; }

    public long DurationMilliseconds { get; }

    public DateTimeOffset StartedAt { get; }

    public DateTimeOffset ExpiresAt { get; }

    /// <summary>What was accepted so far: ordered, and never overlapping.</summary>
    public IReadOnlyList<WatchedRange> WatchedRanges { get; private set; }

    public static PlaybackGrant Open(
        Guid participantId, Guid lessonId, Guid videoId, long durationMilliseconds, DateTimeOffset now, TimeSpan lifetime) =>
        new(Guid.NewGuid(), participantId, lessonId, videoId, durationMilliseconds, now, now + lifetime, []);

    public static PlaybackGrant Reconstitute(
        Guid id, Guid participantId, Guid lessonId, Guid videoId, long durationMilliseconds, DateTimeOffset startedAt, DateTimeOffset expiresAt,
        IReadOnlyList<WatchedRange> watchedRanges) =>
        new(id, participantId, lessonId, videoId, durationMilliseconds, startedAt, expiresAt, watchedRanges);

    /// <summary>
    /// Whether a stretch reported for this lesson by this person can be true; one that is joins the ones already accepted,
    /// and one that is not leaves them as they were.
    /// </summary>
    public bool Accept(Guid participantId, Guid lessonId, long startMilliseconds, long endMilliseconds, DateTimeOffset now)
    {
        if (participantId != ParticipantId || lessonId != LessonId ||
            PlaybackEvidencePolicy.Accept(WatchedRanges, startMilliseconds, endMilliseconds, DurationMilliseconds, StartedAt, ExpiresAt, now) is not { } ranges)
        {
            return false;
        }

        WatchedRanges = ranges;
        return true;
    }
}
