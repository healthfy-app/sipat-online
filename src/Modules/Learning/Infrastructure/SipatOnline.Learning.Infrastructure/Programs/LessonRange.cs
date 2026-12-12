namespace SipatOnline.Learning.Infrastructure.Programs;

/// <summary>Where a Título sits among the training's videos: it holds the videos from Start (exclusive count) to End.</summary>
internal sealed record LessonRange(PlatformCourseLessonEntity Lesson, Guid[] VideoIds, int Start, int End, bool First, bool Last)
{
    /// <summary>An activity after video N belongs to the Título that holds video N (before the first video: the first Título).</summary>
    public bool Holds(int afterVideoCount) =>
        (afterVideoCount > Start || (First && afterVideoCount == 0)) && (afterVideoCount <= End || Last);

    public static List<LessonRange> Of(IReadOnlyList<PlatformCourseLessonEntity> lessons, IReadOnlyList<PlatformCourseVideoLinkEntity> links)
    {
        var ranges = new List<LessonRange>(lessons.Count);
        var start = 0;
        for (var index = 0; index < lessons.Count; index++)
        {
            var lesson = lessons[index];
            // a video left without a Título (old trainings) counts in the first one
            var videoIds = links.Where(link => link.LessonId == lesson.Id || (index == 0 && link.LessonId is null)).Select(link => link.VideoId).ToArray();
            ranges.Add(new LessonRange(lesson, videoIds, start, start + videoIds.Length, index == 0, index == lessons.Count - 1));
            start += videoIds.Length;
        }
        return ranges;
    }
}
