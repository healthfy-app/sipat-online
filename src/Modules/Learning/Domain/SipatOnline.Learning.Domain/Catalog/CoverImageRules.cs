namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>What a cover or a picture of the catalog must be: PNG, JPEG or WebP, up to 2 MB, starting like its type.</summary>
public static class CoverImageRules
{
    public const long MaximumSizeBytes = 2 * 1024 * 1024;

    private static readonly string[] Types = ["image/png", "image/jpeg", "image/webp"];

    public static bool IsSizeValid(long sizeBytes) => sizeBytes is >= 1 and <= MaximumSizeBytes;

    /// <summary>The type read from the picture itself, not from what the sender says it is; null when it is none of the accepted ones.</summary>
    public static string? TypeOf(byte[] data) => Types.FirstOrDefault(type => HasSignature(data, type));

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
