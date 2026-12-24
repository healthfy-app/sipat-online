namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>A part the bucket already holds.</summary>
public sealed record StoredUploadPart(int PartNumber, long SizeBytes);
