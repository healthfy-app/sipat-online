using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Tracks;

public enum LearningTrackRevisionStatus
{
    Draft,
    Published
}

public sealed class LearningTrackRevision
{
    public const int MaximumLessonCount = 100;

    private readonly List<LearningLesson> lessons = [];

    private LearningTrackRevision(
        Guid id,
        Guid trackId,
        TenantId tenantId,
        int revisionNumber,
        DateTimeOffset createdAt,
        DateTimeOffset? publishedAt,
        IEnumerable<LearningLesson>? lessons = null)
    {
        Id = id;
        TrackId = trackId;
        TenantId = tenantId;
        RevisionNumber = revisionNumber;
        CreatedAt = createdAt.ToUniversalTime();
        PublishedAt = publishedAt?.ToUniversalTime();
        Status = publishedAt is null
            ? LearningTrackRevisionStatus.Draft
            : LearningTrackRevisionStatus.Published;
        if (lessons is not null)
        {
            this.lessons.AddRange(lessons);
        }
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
                createdAt,
                null));
    }

    public static Result<LearningTrackRevision> Reconstitute(
        Guid id,
        Guid trackId,
        TenantId tenantId,
        int revisionNumber,
        DateTimeOffset createdAt,
        DateTimeOffset? publishedAt,
        IEnumerable<LearningLesson> lessons)
    {
        if (id == Guid.Empty)
        {
            return LearningTrackRevisionErrors.IdRequired;
        }

        var result = CreateDraft(trackId, tenantId, revisionNumber, createdAt);
        if (!result.IsSuccess)
        {
            return result;
        }

        var materializedLessons = lessons.ToArray();
        if (materializedLessons.Length > MaximumLessonCount ||
            materializedLessons.Select(lesson => lesson.Id).Distinct().Count() != materializedLessons.Length ||
            (publishedAt is not null && materializedLessons.Length == 0))
        {
            return LearningTrackRevisionErrors.LessonsInvalid;
        }

        return Result<LearningTrackRevision>.Success(
            new LearningTrackRevision(
                id,
                trackId,
                tenantId,
                revisionNumber,
                createdAt,
                publishedAt,
                materializedLessons));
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

    public Result<LearningTrackRevision> CreateNextDraft(DateTimeOffset createdAt)
    {
        if (Status != LearningTrackRevisionStatus.Published)
        {
            return LearningTrackRevisionErrors.NotPublished;
        }

        var next = CreateDraft(TrackId, TenantId, RevisionNumber + 1, createdAt);
        if (!next.IsSuccess)
        {
            return next;
        }

        foreach (var lesson in lessons)
        {
            var copy = lesson.CopyForNewRevision(next.Value.lessons.Count + 1);
            next.Value.lessons.Add(copy);
        }

        return next;
    }
}
