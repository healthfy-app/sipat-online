namespace SipatOnline.Learning.Application.Videos;

/// <summary>A video sent through the API in one form.</summary>
public sealed record UploadVideoCommand(VideoFile File, NewVideoDetails Details);
