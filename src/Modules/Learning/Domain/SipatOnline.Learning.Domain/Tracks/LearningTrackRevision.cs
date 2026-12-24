using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Tracks;

public sealed class LearningTrackRevision
{
    public const int MaximumLessonCount = 100;

    /// <summary>The revision that holds the lessons taken out of a day somebody had progress in; a real one never gets this far.</summary>
    public const int AsideNumber = int.MaxValue;

    private readonly List<LearningLesson> lessons = [];

    private LearningTrackRevision(
        Guid id,
        Guid trackId,
        TenantId tenantId,
        int revisionNumber,
        DateTimeOffset createdAt)
    {
        Id = id;
        TrackId = trackId;
        TenantId = tenantId;
        RevisionNumber = revisionNumber;
        CreatedAt = createdAt.ToUniversalTime();
        Status = LearningTrackRevisionStatus.Draft;
    }

    public Guid Id { get; }

    public Guid TrackId { get; }

    public TenantId TenantId { get; }

    public int RevisionNumber { get; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public LearningTrackRevisionStatus Status { get; private set; }

    public IReadOnlyList<LearningLesson> Lessons => lessons;

    public static Result<LearningTrackRevision> CreateDraft(
        Guid trackId,
        TenantId tenantId,
        int revisionNumber,
        DateTimeOffset createdAt)
    {
        if (trackId == Guid.Empty || tenantId.IsEmpty)
        {
            return LearningTrackRevisionErrors.OwnerRequired;
        }

        if (revisionNumber < 1)
        {
            return LearningTrackRevisionErrors.NumberInvalid;
        }

        if (createdAt == default)
        {
            return LearningTrackRevisionErrors.CreatedAtRequired;
        }

        return Result<LearningTrackRevision>.Success(
            new LearningTrackRevision(
                Guid.NewGuid(),
                trackId,
                tenantId,
                revisionNumber,
                createdAt));
    }

    public Result<LearningLesson> AddLesson(
        string? title,
        string? description,
        string? providerAssetReference,
        long durationMilliseconds,
        bool isBonus = false)
    {
        if (Status != LearningTrackRevisionStatus.Draft)
        {
            return LearningTrackRevisionErrors.Immutable;
        }

        if (lessons.Count >= MaximumLessonCount)
        {
            return LearningTrackRevisionErrors.LessonLimit;
        }

        var lesson = LearningLesson.Create(
            title,
            description,
            providerAssetReference,
            durationMilliseconds,
            lessons.Count + 1,
            isBonus);
        if (!lesson.IsSuccess)
        {
            return lesson;
        }

        lessons.Add(lesson.Value);
        return lesson;
    }

    public Result<LearningTrackRevision> Publish(DateTimeOffset publishedAt)
    {
        if (Status != LearningTrackRevisionStatus.Draft)
        {
            return LearningTrackRevisionErrors.AlreadyPublished;
        }

        if (lessons.Count == 0)
        {
            return LearningTrackRevisionErrors.Empty;
        }

        if (publishedAt == default)
        {
            return LearningTrackRevisionErrors.PublishedAtRequired;
        }

        PublishedAt = publishedAt.ToUniversalTime();
        Status = LearningTrackRevisionStatus.Published;
        return Result<LearningTrackRevision>.Success(this);
    }
}
