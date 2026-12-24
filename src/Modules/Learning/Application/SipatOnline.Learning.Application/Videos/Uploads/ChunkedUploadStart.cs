namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>A multipart upload in the bucket, sent in parts of <see cref="PartSizeBytes"/> (the last one may be smaller).</summary>
public sealed record ChunkedUploadStart(Guid VideoId, string UploadId, long PartSizeBytes, int PartCount);
