namespace SipatOnline.Learning.Endpoints.Videos;

public sealed record StoredUploadPartsResponse(IReadOnlyList<StoredUploadPartResponse> Parts);
