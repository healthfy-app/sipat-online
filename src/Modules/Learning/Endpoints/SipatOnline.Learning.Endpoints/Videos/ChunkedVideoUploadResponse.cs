namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>The browser sends parts of <see cref="PartSizeBytes"/> (the last one smaller), asking for links in batches.</summary>
public sealed record ChunkedVideoUploadResponse(
    string Mode,
    Guid VideoId,
    string UploadId,
    long PartSizeBytes,
    int PartCount,
    int MaxPartsPerRequest,
    long MaxSizeBytes);
