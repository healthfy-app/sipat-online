namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The Títulos of a company's training and the videos of each, in order; null leaves them as they are.</summary>
public sealed record SetTrainingStructureCommand(Guid CourseId, IReadOnlyList<CourseLessonDraft>? Lessons);
