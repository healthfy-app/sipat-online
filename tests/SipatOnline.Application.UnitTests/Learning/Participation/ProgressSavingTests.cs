using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Application.UnitTests.Learning.Participation;

/// <summary>What is kept of what someone watches, one save at a time.</summary>
public sealed class ProgressSavingTests
{
    private readonly ParticipationScene scene = new();
    private readonly List<string> journal = [];
    private readonly LearningLessonContext lesson;

    public ProgressSavingTests() => lesson = scene.GiveLesson();

    [Fact]
    public async Task The_first_save_creates_the_progress()
    {
        var store = new FakeLessonProgressStore(journal);

        var saved = await Position(store, 30_000);

        Assert.Equal(["begin", "hold", "day", "add", "commit"], journal);
        Assert.Same(store.Kept, saved.Value);
        Assert.Equal((30_000L, 80, lesson.RevisionId), (saved.Value.LastPlaybackPositionMilliseconds, saved.Value.CompletionThresholdPercent, saved.Value.RevisionId));
    }

    [Fact]
    public async Task The_next_ones_go_on_from_it()
    {
        var store = new FakeLessonProgressStore(journal) { Kept = scene.Watched(20_000, of: lesson) };

        var saved = await Position(store, 30_000);

        Assert.Equal(["begin", "hold", "save", "commit"], journal);
        Assert.Equal((20_000L, 30_000L), (saved.Value.WatchedMilliseconds, saved.Value.LastPlaybackPositionMilliseconds));
    }

    [Fact]
    public async Task Two_first_saves_at_once_end_up_in_one_progress()
    {
        var store = new FakeLessonProgressStore(journal) { CreatedByAnother = scene.Watched(20_000, of: lesson) };

        var saved = await Range(store, 10_000, 40_000);

        Assert.Equal(["begin", "evidence", "hold", "day", "add", "hold", "save", "commit"], journal);
        // what the other one wrote is still there
        Assert.Equal([new WatchedRange(0, 40_000)], saved.Value.WatchedRanges);
    }

    [Fact]
    public async Task A_progress_of_another_revision_of_the_day_is_left_alone()
    {
        var other = scene.Watched(20_000, of: lesson with { RevisionId = Guid.NewGuid() });

        Assert.Equal(LearningErrors.RevisionMismatch, (await Position(new FakeLessonProgressStore(journal) { Kept = other }, 30_000)).Error);
        Assert.Equal(LearningErrors.RevisionMismatch, (await Position(new FakeLessonProgressStore(journal) { CreatedByAnother = other }, 30_000)).Error);
        Assert.DoesNotContain("commit", journal);
        Assert.Equal(0, other.LastPlaybackPositionMilliseconds);
    }

    [Fact]
    public async Task A_video_that_left_the_day_while_its_page_was_open_starts_nothing()
    {
        var store = new FakeLessonProgressStore(journal) { LeftTheDay = true };

        Assert.Equal(LearningErrors.RevisionMismatch, (await Position(store, 30_000)).Error);
        Assert.Null(store.Kept);
        Assert.DoesNotContain("commit", journal);
    }

    [Fact]
    public async Task What_cannot_be_is_not_kept()
    {
        Assert.False((await Position(new FakeLessonProgressStore(journal), lesson.DurationMilliseconds + 1)).IsSuccess);
        Assert.False((await Position(new FakeLessonProgressStore(journal) { Kept = scene.Watched(0, of: lesson) }, -1)).IsSuccess);

        Assert.Equal(["begin", "hold", "begin", "hold"], journal);
    }

    [Fact]
    public async Task A_stretch_counts_with_the_place_it_stopped_at()
    {
        var store = new FakeLessonProgressStore(journal);

        var saved = await Range(store, 0, 85_000);

        // the evidence is checked inside the transaction of the save, and one commit keeps both
        Assert.Equal(["begin", "evidence", "hold", "day", "add", "commit"], journal);
        Assert.Equal((85_000L, 85_000L, true), (saved.Value.WatchedMilliseconds, saved.Value.LastPlaybackPositionMilliseconds, saved.Value.IsCompleted));
    }

    [Fact]
    public async Task A_stretch_that_cannot_be_true_is_refused_before_the_progress_is_read()
    {
        var store = new FakeLessonProgressStore(journal);

        Assert.Equal(LearningErrors.EvidenceInvalid, (await Range(store, 0, 85_000, isTrue: false)).Error);
        Assert.Equal(["begin", "evidence"], journal);
    }

    [Fact]
    public async Task Nothing_is_kept_of_a_video_that_is_not_theirs()
    {
        var saved = await new SavePlaybackPosition(scene.Lessons, Saving(new FakeLessonProgressStore(journal)))
            .HandleAsync(new(lesson.TrackId, Guid.NewGuid(), 1_000), CancellationToken.None);

        Assert.Equal(LearningErrors.LessonNotFound, saved.Error);
        Assert.Empty(journal);
    }

    private ProgressSaving Saving(FakeLessonProgressStore store) =>
        new(store, new FakeUnitOfWork(journal), new LearningProgressOptions { CompletionThresholdPercent = 80 }, scene.Clock);

    private Task<Result<LearningProgress>> Position(FakeLessonProgressStore store, long position) =>
        new SavePlaybackPosition(scene.Lessons, Saving(store)).HandleAsync(new(lesson.TrackId, lesson.LessonId, position), CancellationToken.None);

    private Task<Result<LearningProgress>> Range(FakeLessonProgressStore store, long start, long end, bool isTrue = true) =>
        new RecordPlaybackRange(scene.Lessons, new Evidence(isTrue, journal), Saving(store))
            .HandleAsync(new(lesson.TrackId, lesson.LessonId, Guid.NewGuid(), start, end, end), CancellationToken.None);

    private sealed class Evidence(bool isTrue, List<string> journal) : IPlaybackEvidenceVerifier
    {
        public Task<bool> VerifyRangeAsync(
            Guid sessionId, Guid participantId, Guid lessonId, long startMilliseconds, long endMilliseconds, CancellationToken cancellationToken)
        {
            journal.Add("evidence");
            return Task.FromResult(isTrue);
        }
    }
}
