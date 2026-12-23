namespace SipatOnline.Learning.Endpoints.Videos;

public sealed record SignChunkedUploadPartsRequest(string? UploadId, IReadOnlyList<int>? PartNumbers);
