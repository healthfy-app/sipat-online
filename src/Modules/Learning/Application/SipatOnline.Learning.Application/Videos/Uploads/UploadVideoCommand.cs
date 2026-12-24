using SipatOnline.Learning.Application.Videos.Playing;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>A video sent through the API in one form.</summary>
public sealed record UploadVideoCommand(VideoFile File, NewVideoDetails Details);
