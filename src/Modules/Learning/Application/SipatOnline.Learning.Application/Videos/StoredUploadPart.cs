namespace SipatOnline.Learning.Application.Videos;

/// <summary>A part the bucket already holds.</summary>
public sealed record StoredUploadPart(int PartNumber, long SizeBytes);
