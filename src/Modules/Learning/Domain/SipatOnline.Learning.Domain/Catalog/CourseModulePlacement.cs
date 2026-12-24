namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Places a game module in the course track after the given number of videos (0 = before the first).</summary>
/// <param name="OpensLessonId">The Título it opens, as in <see cref="GridGame"/>; none in a day by itself.</param>
public sealed record CourseModulePlacement(Guid ModuleId, int AfterVideoCount, Guid? OpensLessonId = null);
