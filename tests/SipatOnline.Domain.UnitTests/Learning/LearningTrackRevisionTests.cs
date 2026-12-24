using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Domain.UnitTests.Learning;

public sealed class LearningTrackRevisionTests
{
    private static readonly TenantId TenantId =
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    [Fact]
    public void PublishedRevision_TakesNoOtherLessonAndIsNotPublishedAgain()
    {
        var trackId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var draftResult = LearningTrackRevision.CreateDraft(trackId, TenantId, 1, now);
        Assert.True(draftResult.IsSuccess);
        var revision = draftResult.Value;
        var lessonResult = revision.AddLesson("Inspeção segura", null, "asset-123", 60000);
        Assert.True(lessonResult.IsSuccess);
        Assert.True(revision.Publish(now.AddMinutes(1)).IsSuccess);

        var rejectedChange = revision.AddLesson("Outro vídeo", null, "asset-456", 30000);
        var again = revision.Publish(now.AddMinutes(2));

        Assert.Equal(LearningTrackRevisionErrors.Immutable, rejectedChange.Error);
        Assert.Equal(LearningTrackRevisionErrors.AlreadyPublished, again.Error);
        Assert.Equal(lessonResult.Value, Assert.Single(revision.Lessons));
        Assert.Equal(now.AddMinutes(1), revision.PublishedAt);
    }

    [Fact]
    public void RevisionCannotPublishWithoutLessons()
    {
        var draft = LearningTrackRevision.CreateDraft(Guid.NewGuid(), TenantId, 1, DateTimeOffset.UtcNow);
        Assert.True(draft.IsSuccess);

        var result = draft.Value.Publish(DateTimeOffset.UtcNow.AddMinutes(1));

        Assert.False(result.IsSuccess);
        Assert.Equal("learning.revision.empty", result.Error.Code);
    }

    [Fact]
    public void Bonus_lesson_accepts_zero_duration()
    {
        var revision = LearningTrackRevision.CreateDraft(Guid.NewGuid(), TenantId, 1, DateTimeOffset.UtcNow).Value;

        var lesson = revision.AddLesson("Extra do YouTube", null, "youtube:dQw4w9WgXcQ", 0, isBonus: true);

        Assert.True(lesson.IsSuccess);
        Assert.True(lesson.Value.IsBonus);
        Assert.Equal(0, lesson.Value.DurationMilliseconds);
    }

    [Fact]
    public void House_lesson_still_refuses_zero_duration()
    {
        var revision = LearningTrackRevision.CreateDraft(Guid.NewGuid(), TenantId, 1, DateTimeOffset.UtcNow).Value;

        var lesson = revision.AddLesson("Vídeo da casa", null, $"catalog:{Guid.NewGuid():D}", 0);

        Assert.False(lesson.IsSuccess);
        Assert.Equal("learning.lesson.duration_invalid", lesson.Error.Code);
    }
}
