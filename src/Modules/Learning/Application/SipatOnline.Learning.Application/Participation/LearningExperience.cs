using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A day with its videos, as its participant is told of it.</summary>
public sealed record LearningExperience(
    LearningTrackCard Track,
    IReadOnlyList<LearningLessonProgress> Lessons)
{
    public static LearningExperience Of(DeliveredDay day)
    {
        var lessons = day.Lessons.Select(LearningLessonProgress.Of).ToArray();
        return new LearningExperience(LearningTrackCard.Of(day, lessons), lessons);
    }
}
