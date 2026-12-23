namespace SipatOnline.Learning.Application.Catalog;

public sealed record SetCourseVideosCommand(Guid CourseId, IReadOnlyList<Guid>? VideoIds);
