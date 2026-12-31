using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A day with its videos, as its participant is told of it.</summary>
public sealed record LearningExperience(
    LearningTrackCard Track,
    IReadOnlyList<LearningLessonProgress> Lessons)
{
    public static LearningExperience Of(DeliveredDay day) => Of(day, ParticipantDoor.Instance);

    /// <summary>The same, for who opens its pictures by another door.</summary>
    public static LearningExperience Of(DeliveredDay day, IDayDoor door)
    {
        var lessons = day.Lessons.Select(lesson => LearningLessonProgress.Of(lesson, door)).ToArray();
        return new LearningExperience(LearningTrackCard.Of(day, lessons, door), lessons);
    }
}
