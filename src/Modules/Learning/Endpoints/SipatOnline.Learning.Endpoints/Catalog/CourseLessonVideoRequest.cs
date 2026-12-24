namespace SipatOnline.Learning.Endpoints.Catalog;

/// <param name="Title">The name the video has in this lesson alone; none keeps the one of the library.</param>
public sealed record CourseLessonVideoRequest(Guid VideoId, string? Title);
