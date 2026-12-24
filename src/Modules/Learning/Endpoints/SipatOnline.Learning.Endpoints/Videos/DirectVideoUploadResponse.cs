namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>The browser PUTs the file to <see cref="UploadUrl"/> with exactly <see cref="Headers"/>, then calls complete.</summary>
public sealed record DirectVideoUploadResponse(
    string Mode,
    Guid VideoId,
    string UploadUrl,
    string Method,
    IReadOnlyDictionary<string, string> Headers,
    DateTimeOffset ExpiresAt,
    long MaxSizeBytes);
