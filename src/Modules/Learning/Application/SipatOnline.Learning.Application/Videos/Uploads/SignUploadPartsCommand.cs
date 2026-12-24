namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <param name="OwnerId">The company that sends it as its own; none for the operation.</param>
public sealed record SignUploadPartsCommand(Guid VideoId, string? UploadId, IReadOnlyList<int>? PartNumbers, Guid? OwnerId = null);
