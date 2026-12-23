namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>A game in the middle of a video, and when it comes in.</summary>
public sealed record VideoCheckpointDto(long TimeMilliseconds, Guid ModuleId);
