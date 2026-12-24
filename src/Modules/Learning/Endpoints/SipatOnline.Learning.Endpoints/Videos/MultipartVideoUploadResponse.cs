namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>The browser sends the file in the API's multipart form.</summary>
public sealed record MultipartVideoUploadResponse(string Mode, long MaxSizeBytes);
