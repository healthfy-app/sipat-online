using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Progress;

public sealed class LearningProgress
{
    private LearningProgress(Guid id, WatchedLesson lesson, KeptProgress kept)
    {
        Id = id;
        TenantId = lesson.TenantId;
        ParticipantId = lesson.ParticipantId;
        TrackId = lesson.TrackId;
        RevisionId = lesson.RevisionId;
        LessonId = lesson.LessonId;
        DurationMilliseconds = lesson.DurationMilliseconds;
        CompletionThresholdPercent = lesson.CompletionThresholdPercent;
        LastPlaybackPositionMilliseconds = kept.LastPlaybackPositionMilliseconds;
        FirstStartedAt = kept.FirstStartedAt.ToUniversalTime();
        LastAccessedAt = kept.LastAccessedAt.ToUniversalTime();
        CompletedAt = kept.CompletedAt?.ToUniversalTime();
        WatchedRanges = [.. kept.WatchedRanges.OrderBy(range => range.StartMilliseconds)];
    }

    public Guid Id { get; }

    public TenantId TenantId { get; }

    public Guid ParticipantId { get; }

    public Guid TrackId { get; }

    public Guid RevisionId { get; }

    public Guid LessonId { get; }

    public long DurationMilliseconds { get; }

    public int CompletionThresholdPercent { get; }

    public long LastPlaybackPositionMilliseconds { get; private set; }

    public DateTimeOffset FirstStartedAt { get; }

    public DateTimeOffset LastAccessedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>What was watched so far: ordered, and never overlapping.</summary>
    public IReadOnlyList<WatchedRange> WatchedRanges { get; private set; }

    public long WatchedMilliseconds => WatchedRanges.Sum(range => range.LengthMilliseconds);

    public int WatchedPercentage =>
        (int)Math.Min(100m, (decimal)WatchedMilliseconds * 100 / DurationMilliseconds);

    public bool IsCompleted => CompletedAt is not null;

    private bool HasWatchedEnough => (decimal)WatchedMilliseconds * 100 >= (decimal)DurationMilliseconds * CompletionThresholdPercent;

    public static Result<LearningProgress> Start(WatchedLesson lesson, DateTimeOffset startedAt)
    {
        if (Refuse(lesson, startedAt) is { } refused) return refused;
        return Result<LearningProgress>.Success(
            new LearningProgress(Guid.NewGuid(), lesson, new KeptProgress(0, startedAt, startedAt, null, [])));
    }

    public static Result<LearningProgress> Reconstitute(Guid id, WatchedLesson lesson, KeptProgress kept)
    {
        if (id == Guid.Empty) return LearningProgressErrors.IdRequired;
        if (Refuse(lesson, kept.FirstStartedAt) is { } refused) return refused;
        if (!kept.FitsIn(lesson.DurationMilliseconds)) return LearningProgressErrors.PersistedDataInvalid;

        var progress = new LearningProgress(id, lesson, kept);
        if (progress.IsCompleted != progress.HasWatchedEnough) return LearningProgressErrors.CompletionInvalid;
        return Result<LearningProgress>.Success(progress);
    }

    public Result<LearningProgress> SavePlaybackPosition(long positionMilliseconds, DateTimeOffset accessedAt)
    {
        if (positionMilliseconds < 0 || positionMilliseconds > DurationMilliseconds)
        {
            return LearningProgressErrors.PositionInvalid;
        }

        if (accessedAt == default)
        {
            return LearningProgressErrors.AccessDateInvalid;
        }

        // a save that arrives after a newer one (requests racing) changes nothing: the newer position stays
        if (accessedAt < LastAccessedAt)
        {
            return Result<LearningProgress>.Success(this);
        }

        LastPlaybackPositionMilliseconds = positionMilliseconds;
        LastAccessedAt = accessedAt.ToUniversalTime();
        return Result<LearningProgress>.Success(this);
    }

    public Result<LearningProgress> RecordVerifiedRange(
        long startMilliseconds,
        long endMilliseconds,
        DateTimeOffset verifiedAt)
    {
        var verified = new WatchedRange(startMilliseconds, endMilliseconds);
        if (!verified.FitsIn(DurationMilliseconds)) return LearningProgressErrors.RangeInvalid;
        // a range that arrives after a newer save (requests racing) still counts: what was watched does not depend on order
        if (verifiedAt == default) return LearningProgressErrors.VerificationDateInvalid;

        WatchedRanges = WatchedRange.Merge(WatchedRanges, verified);
        if (verifiedAt > LastAccessedAt) LastAccessedAt = verifiedAt.ToUniversalTime();
        if (CompletedAt is null && HasWatchedEnough) CompletedAt = verifiedAt.ToUniversalTime();
        return Result<LearningProgress>.Success(this);
    }

    /// <summary>Why no progress is kept of this video from this moment on; none when it is.</summary>
    private static DomainError? Refuse(WatchedLesson lesson, DateTimeOffset startedAt)
    {
        if (lesson.TenantId.IsEmpty || lesson.ParticipantId == Guid.Empty || lesson.TrackId == Guid.Empty ||
            lesson.RevisionId == Guid.Empty || lesson.LessonId == Guid.Empty)
        {
            return LearningProgressErrors.IdentitiesRequired;
        }

        if (lesson.DurationMilliseconds <= 0) return LearningProgressErrors.DurationInvalid;
        if (lesson.CompletionThresholdPercent is < 1 or > 100) return LearningProgressErrors.ThresholdInvalid;
        return startedAt == default ? LearningProgressErrors.DateRequired : null;
    }
}
