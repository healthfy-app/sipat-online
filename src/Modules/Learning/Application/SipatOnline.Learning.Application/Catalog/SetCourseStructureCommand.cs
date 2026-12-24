using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The lessons of a training, in order, and the videos of each.</summary>
public sealed record SetCourseStructureCommand(Guid CourseId, IReadOnlyList<CourseLessonDraft>? Lessons);
