using System.Text.Json;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Domain.UnitTests.Learning.Progress;

/// <summary>
/// The day as the participant's screen counts it while a save is on its way (dayProgress.ts). Both sides read the same
/// cases, so the two counts cannot drift apart.
/// </summary>
public sealed class DayProgressSharedCasesTests
{
    private static readonly IReadOnlyDictionary<string, Case> Cases = JsonSerializer
        .Deserialize<IReadOnlyList<Case>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "shared", "day-progress.json")), JsonSerializerOptions.Web)!
        .ToDictionary(item => item.Name);

    public static TheoryData<string> Names => [.. Cases.Keys];

    [Theory, MemberData(nameof(Names))]
    public void The_server_counts_the_day_as_the_screen_does(string name)
    {
        var expected = Cases[name];
        var counted = expected.Lessons.Where(lesson => !lesson.IsBonus).ToList();
        var completed = counted.Count(lesson => lesson.IsCompleted);

        Assert.Equal(expected.CompletedLessonCount, completed);
        Assert.Equal(expected.ProgressPercentage, DayProgress.Percentage(counted.Count, completed,
            counted.Sum(lesson => lesson.DurationMilliseconds),
            counted.Sum(lesson => lesson.DurationMilliseconds * lesson.WatchedPercentage / 100)));
    }

    private sealed record Case(string Name, IReadOnlyList<Lesson> Lessons, int CompletedLessonCount, int ProgressPercentage);

    private sealed record Lesson(long DurationMilliseconds, int WatchedPercentage, bool IsCompleted, bool IsBonus);
}
