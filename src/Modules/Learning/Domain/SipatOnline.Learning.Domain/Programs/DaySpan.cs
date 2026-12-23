using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Domain.Programs;

/// <summary>Where a day (a Título) sits among the videos of its training: after the first <paramref name="Start"/> of them.</summary>
internal sealed record DaySpan(GridLesson Lesson, IReadOnlyList<Guid> VideoIds, int Start, bool First, bool Last)
{
    /// <summary>
    /// A game that opens a day is of that day. Any other after video N is of the day that holds video N, and one before
    /// every video is of the first day.
    /// </summary>
    public bool Holds(GridGame game) => game.OpensLessonId is { } opened
        ? opened == Lesson.Id
        : (game.AfterVideoCount > Start || (First && game.AfterVideoCount == 0)) && (game.AfterVideoCount <= Start + VideoIds.Count || Last);

    /// <summary>After how many of the day's own videos the game opens.</summary>
    public int PlaceOf(GridGame game) => game.OpensLessonId is null ? Math.Clamp(game.AfterVideoCount - Start, 0, VideoIds.Count) : 0;

    public static IReadOnlyList<DaySpan> Of(TrainingGrid grid)
    {
        var spans = new List<DaySpan>(grid.Lessons.Count);
        var start = 0;
        for (var index = 0; index < grid.Lessons.Count; index++)
        {
            var (lesson, first) = (grid.Lessons[index], index == 0);
            // a video left without a Título (old trainings) counts in the first one
            Guid[] videoIds = [.. grid.Videos.Where(video => video.LessonId == lesson.Id || (first && video.LessonId is null)).Select(video => video.VideoId)];
            spans.Add(new DaySpan(lesson, videoIds, start, first, index == grid.Lessons.Count - 1));
            start += videoIds.Length;
        }

        return spans;
    }
}
