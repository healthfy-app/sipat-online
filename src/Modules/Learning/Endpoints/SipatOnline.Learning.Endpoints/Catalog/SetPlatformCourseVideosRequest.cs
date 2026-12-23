namespace SipatOnline.Learning.Endpoints.Catalog;

public sealed record SetPlatformCourseVideosRequest(IReadOnlyList<Guid>? VideoIds);
