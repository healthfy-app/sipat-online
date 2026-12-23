namespace SipatOnline.Learning.Application.Catalog;

public sealed record SetCourseCoverCommand(Guid CourseId, CoverFile File);
