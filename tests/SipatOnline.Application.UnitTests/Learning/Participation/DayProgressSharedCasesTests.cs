using SipatOnline.Learning.Application.Participation;
using SipatOnline.Tests;

namespace SipatOnline.Application.UnitTests.Learning.Participation;

/// <summary>The day as the participant's screen counts it while a save is on its way (dayProgress.ts).</summary>
public sealed class DayProgressSharedCasesTests
{
    private static readonly IReadOnlyDictionary<string, Case> Cases = SharedCases.Read<Case>("day-progress.json", item => item.Name);

    public static TheoryData<string> Names => [.. Cases.Keys];

    [Theory, MemberData(nameof(Names))]
    public void The_server_counts_the_day_as_the_screen_does(string name)
    {
        var expected = Cases[name];

        var card = LearningTrackCard.Of(ParticipationScene.Day(), [.. expected.Lessons.Select(lesson => lesson.AsKept())], ParticipantDoor.Instance);

        Assert.Equal((expected.CompletedLessonCount, expected.ProgressPercentage), (card.CompletedLessonCount, card.ProgressPercentage));
    }

    private sealed record Case(string Name, IReadOnlyList<Lesson> Lessons, int CompletedLessonCount, int ProgressPercentage);

    /// <param name="WatchedMilliseconds">What was watched, where the percentage, rounded down, does not give it back.</param>
    private sealed record Lesson(long DurationMilliseconds, int WatchedPercentage, bool IsCompleted, bool IsBonus, long? WatchedMilliseconds = null)
    {
        public LearningLessonProgress AsKept() => new(
            Guid.NewGuid(), "Vídeo", null, 1, DurationMilliseconds, 0, WatchedPercentage, IsCompleted, null,
            WatchedMilliseconds: WatchedMilliseconds ?? DurationMilliseconds * WatchedPercentage / 100, IsBonus: IsBonus);
    }
}
