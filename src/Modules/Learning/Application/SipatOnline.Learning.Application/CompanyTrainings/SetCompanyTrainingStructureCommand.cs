using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The Títulos of a company's training and the videos of each, in order.</summary>
public sealed record SetCompanyTrainingStructureCommand(Guid CourseId, IReadOnlyList<CourseLessonDraft>? Lessons);
