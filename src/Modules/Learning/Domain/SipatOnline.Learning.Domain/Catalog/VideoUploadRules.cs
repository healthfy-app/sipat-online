namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>What a video file sent to the library must be: MP4 or WebM, up to 2 GB, starting like its declared format.</summary>
public static class VideoUploadRules
{
    public const long MaximumSizeBytes = 2L * 1024 * 1024 * 1024;

    public static bool IsVideoContentType(string? contentType) => contentType is "video/mp4" or "video/webm";

    /// <summary>True when the first bytes match the declared format: <c>ftyp</c> at offset 4 for MP4, the EBML magic for WebM.</summary>
    public static bool HasSignature(ReadOnlySpan<byte> header, string contentType) =>
        contentType switch
        {
            "video/mp4" => header.Length >= 8 && header.Slice(4, 4).SequenceEqual("ftyp"u8),
            "video/webm" => header.Length >= 4 && header[..4].SequenceEqual(new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }),
            _ => false
        };
}
