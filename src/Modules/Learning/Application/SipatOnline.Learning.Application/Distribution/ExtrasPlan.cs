using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>
/// What reaches a day people already follow when only the extras of its course changed: the ones added or taken out, and
/// the YouTube or Vimeo ones that now have their length and start to count. Every house lesson keeps its row (id,
/// progress, completion, certificate), and the answers given to the games in the middle of a house video follow that
/// video to its new place.
/// </summary>
public static class ExtrasPlan
{
    /// <summary>Null when anything else changed (a house video added, removed or moved, other games), or nothing at all.</summary>
    public static DayChange? Of(PublishedDay day, DayContent next, DayWork work)
    {
        if (day.Lessons.Count == 0 || day.Content is not { } content || content.Videos.Count != day.Lessons.Count) return null;
        if (!DayPlan.CanFollow(day, next) || day.HasVideosOf(next)) return null;
        var extras = day.Lessons.Where(lesson => lesson.IsBonus).Select(lesson => lesson.Reference).ToHashSet();
        if (!extras.All(LessonReference.IsBonus)) return null;

        // the videos that counted and still do, by their place before and now; an extra that starts to count is none of them
        var (had, has) = (day.References, next.References);
        var before = Enumerable.Range(0, had.Count).Where(index => !day.Lessons[index].IsBonus).ToArray();
        var now = Enumerable.Range(0, has.Count).Where(index => !next.IsBonus(index) && !extras.Contains(has[index])).ToArray();
        if (!before.Select(index => had[index]).SequenceEqual(now.Select(index => has[index]))) return null;

        var lessons = DayPlan.Lessons(day, next, work with { Aside = [] });
        // an extra someone watched does not go this way, nor an answer that is of none of the videos that stay
        if (lessons.Aside.Count > 0 || !HasSameGames(content, next.Content, before, now)) return null;
        if (work.Answered.Where(ActivityIds.IsInTheMiddle).Any(id => ActivityIds.CheckpointLessonIndex(id) is not { } index || !before.Contains(index)))
            return null;

        return new DayChange(lessons, ActivityIds.VideoMoves(content, before.Zip(now), work.Answered));
    }

    /// <summary>The answers are kept by the place of the game, so the games must be the very same ones, and none in an extra.</summary>
    private static bool HasSameGames(LearningContentSnapshot had, LearningContentSnapshot has, int[] before, int[] now) =>
        had.GamificationEnabled == has.GamificationEnabled
        && had.Placements.Select(place => place.ModuleId).SequenceEqual(has.Placements.Select(place => place.ModuleId))
        && Enumerable.Range(0, has.Videos.Count).Except(now).All(index => has.Videos[index].Checkpoints.Count == 0)
        && before.Zip(now).All(video => had.Videos[video.First].Checkpoints.SequenceEqual(has.Videos[video.Second].Checkpoints));
}
