namespace SipatOnline.Learning.Endpoints.Videos;

public sealed record CompletePlatformVideoUploadRequest(string? Title, long DurationMilliseconds, Guid? CourseId);
