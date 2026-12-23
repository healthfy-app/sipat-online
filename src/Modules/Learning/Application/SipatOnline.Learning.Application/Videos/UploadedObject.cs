namespace SipatOnline.Learning.Application.Videos;

/// <summary>What the bucket holds for an upload: its size, its stored Content-Type and its first bytes (at most 12).</summary>
public sealed record UploadedObject(long SizeBytes, string ContentType, byte[] Header);
