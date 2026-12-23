namespace SipatOnline.Learning.Application.Videos;

/// <summary>A presigned PUT for one part of a multipart upload.</summary>
public sealed record SignedUploadPart(int PartNumber, Uri UploadUrl);
