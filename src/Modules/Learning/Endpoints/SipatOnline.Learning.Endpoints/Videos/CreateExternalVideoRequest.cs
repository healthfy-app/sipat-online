namespace SipatOnline.Learning.Endpoints.Videos;

public sealed record CreateExternalVideoRequest(string? Provider, string? Url, string? Title, long? DurationMilliseconds);
