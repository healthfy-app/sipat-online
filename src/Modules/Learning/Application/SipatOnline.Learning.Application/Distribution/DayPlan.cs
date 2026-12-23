namespace SipatOnline.Learning.Application.Distribution;

/// <summary>How a day the company already has becomes what its training has now. It decides, and reads and writes nothing.</summary>
public static class DayPlan
{
    /// <summary>Nobody started the day: where its videos changed, its lessons are made again.</summary>
    public static DayChange Again(PublishedDay day, DayContent next) => new(
        day.HasVideosOf(next) ? null
            : new LessonsChange([.. day.Lessons.Select(lesson => lesson.Id)], [], [.. next.Lessons.Select(lesson => new LessonPlace(null, lesson))]),
        []);

    /// <summary>
    /// People already started the day: the videos and games added, moved or taken out go in around what was done, and
    /// nothing anyone did is lost. A video that stays keeps its lesson (progress, completion); one taken out with progress
    /// leaves the day with that progress kept, and has it back if it returns; the answers follow their game to its new
    /// place, and those of a game taken out are kept aside. Null when nothing changed, or it cannot be followed.
    /// </summary>
    public static DayChange? Around(PublishedDay day, DayContent next, DayWork work)
    {
        if (day.Content is not { } content || day.IsAs(next) || !CanFollow(day, next)) return null;
        return new DayChange(day.HasVideosOf(next) ? null : Lessons(day, next, work),
            ActivityIds.ActivityMoves(content, day.References, next.Content, next.References, work.Answered));
    }

    /// <summary>The lessons whose video the course does not have any more.</summary>
    public static IReadOnlyList<PublishedLesson> Leaving(PublishedDay day, DayContent next)
    {
        var wanted = next.References.ToHashSet();
        return [.. day.Lessons.Where(lesson => !wanted.Contains(lesson.Reference))];
    }

    /// <summary>
    /// Lessons are told apart by what they play: the same thing twice in a day cannot be followed. And what a new video
    /// needs to become a lesson is checked before anything is touched.
    /// </summary>
    internal static bool CanFollow(PublishedDay day, DayContent next) =>
        next.Refused is null && EachOnce(day.References) && EachOnce(next.References);

    internal static LessonsChange Lessons(PublishedDay day, DayContent next, DayWork work)
    {
        var leaving = Leaving(day, next).ToLookup(lesson => work.Watched.Contains(lesson.Id), lesson => lesson.Id);
        // a video that comes back finds the lesson it left with, progress and all
        var stays = day.Lessons.Concat(work.Aside).GroupBy(lesson => lesson.Reference).ToDictionary(group => group.Key, group => group.First());
        return new LessonsChange([.. leaving[false]], [.. leaving[true]],
            [.. next.Lessons.Select(draft => stays.TryGetValue(draft.Lesson.ProviderAssetReference, out var lesson)
                ? new LessonPlace(lesson.Id, lesson.IsBonus ? draft : null)
                : new LessonPlace(null, draft))]);
    }

    private static bool EachOnce(IReadOnlyList<string> references) => references.Distinct().Count() == references.Count;
}
