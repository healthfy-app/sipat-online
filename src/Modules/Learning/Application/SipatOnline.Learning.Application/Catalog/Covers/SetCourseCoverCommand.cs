namespace SipatOnline.Learning.Application.Catalog.Covers;

/// <param name="File">None when no picture was sent.</param>
public sealed record SetCourseCoverCommand(Guid CourseId, CoverFile? File);
