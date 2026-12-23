using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Endpoints.Tracks;

public sealed record LearningLessonResponse(Guid Id, string Title, string? Description, int Position, long DurationMilliseconds)
{
    public static LearningLessonResponse From(LearningLesson lesson) =>
        new(lesson.Id, lesson.Title, lesson.Description, lesson.Position, lesson.DurationMilliseconds);
}
