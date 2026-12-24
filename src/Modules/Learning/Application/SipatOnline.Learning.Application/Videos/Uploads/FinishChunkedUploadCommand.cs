namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <param name="OwnerId">The company that sends it as its own; none for the operation.</param>
public sealed record FinishChunkedUploadCommand(Guid VideoId, string? UploadId, Guid? OwnerId = null);
