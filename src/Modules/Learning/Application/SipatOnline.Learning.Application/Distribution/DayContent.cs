using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>What a course brings to a day: its name, what is frozen with it, and the lessons its videos make, in order.</summary>
/// <param name="Refused">Why one of the videos cannot be a lesson; null when each made its own.</param>
public sealed record DayContent(PlatformCourse Course, LearningContentSnapshot Content, IReadOnlyList<LearningLesson> Lessons, DomainError? Refused)
{
    /// <summary>What each video of the course is played by, in order.</summary>
    public IReadOnlyList<string> References => [.. Course.Videos.Select(LessonReference.For)];

    public bool IsBonus(int index) => CourseSnapshots.IsBonus(Course.Videos[index]);

    /// <summary>Makes the videos lessons of a revision still being written; one that cannot be is left out, and said.</summary>
    public static DayContent In(LearningTrackRevision revision, PlatformCourse course, LearningContentSnapshot content)
    {
        var lessons = new List<LearningLesson>(course.Videos.Count);
        DomainError? refused = null;
        foreach (var video in course.Videos)
        {
            var lesson = revision.AddLesson(
                video.Title, null, LessonReference.For(video), video.DurationMilliseconds, CourseSnapshots.IsBonus(video));
            if (lesson.IsSuccess) lessons.Add(lesson.Value);
            else refused ??= lesson.Error;
        }

        return new DayContent(course, content, lessons, refused);
    }
}
