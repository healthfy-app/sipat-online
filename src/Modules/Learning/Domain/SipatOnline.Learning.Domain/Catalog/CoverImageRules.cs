namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>What a cover or a picture of the catalog must be: PNG, JPEG or WebP, up to 2 MB, starting like its type.</summary>
public static class CoverImageRules
{
    public const long MaximumSizeBytes = 2 * 1024 * 1024;

    /// <summary>The first bytes of a PNG, JPEG or WebP image, as its type says it is.</summary>
    public static bool HasSignature(byte[] data, string contentType) =>
        contentType switch
        {
            "image/png" => data.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "image/jpeg" => data.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            "image/webp" => data.Length >= 12 &&
                              data.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                              data.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
}
