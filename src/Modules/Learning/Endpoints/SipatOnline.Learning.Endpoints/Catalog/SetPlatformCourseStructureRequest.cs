using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Endpoints.Catalog;

public sealed record SetPlatformCourseStructureRequest(IReadOnlyList<CourseLessonRequest>? Lessons)
{
    /// <summary>None when no list was sent, which is not an empty one.</summary>
    internal IReadOnlyList<CourseLessonDraft>? ToLessons() => Lessons?.Select(lesson => lesson.ToDraft()).ToArray();
}
