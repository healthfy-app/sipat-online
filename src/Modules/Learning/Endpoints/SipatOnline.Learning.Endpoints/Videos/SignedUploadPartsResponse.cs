namespace SipatOnline.Learning.Endpoints.Videos;

public sealed record SignedUploadPartsResponse(IReadOnlyList<SignedUploadPartResponse> Parts);
