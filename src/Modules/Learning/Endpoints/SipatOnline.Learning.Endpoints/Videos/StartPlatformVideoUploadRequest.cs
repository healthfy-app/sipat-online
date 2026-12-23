namespace SipatOnline.Learning.Endpoints.Videos;

public sealed record StartPlatformVideoUploadRequest(string? ContentType, long SizeBytes, string? Title = null, long? DurationMilliseconds = null);
