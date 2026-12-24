namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <param name="Title">With it, the video shows up in the library as "Uploading" right away, so other operators see it is coming.</param>
/// <param name="OwnerId">The company that sends it as its own; none for the operation.</param>
public sealed record StartChunkedVideoUploadCommand(string? ContentType, long SizeBytes, string? Title = null, long? DurationMilliseconds = null, Guid? OwnerId = null);
