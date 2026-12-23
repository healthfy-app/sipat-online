using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Catalog;

/// <summary>A lesson of a training ("Aula", or "Título" in a company's), with its videos in order.</summary>
public sealed record PlatformCourseLessonDto(Guid Id, string Title, string? Description, IReadOnlyList<Guid> VideoIds)
{
    public static PlatformCourseLessonDto From(PlatformCourseLesson lesson) => new(lesson.Id, lesson.Title, lesson.Description, lesson.VideoIds);
}
