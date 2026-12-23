namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>Places a game module in the course track after the given number of videos (0 = before the first).</summary>
public sealed record CourseModulePlacement(Guid ModuleId, int AfterVideoCount);
