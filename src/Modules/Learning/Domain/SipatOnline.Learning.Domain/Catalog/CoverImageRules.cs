using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>What a cover or a picture of the catalog must be: PNG, JPEG or WebP, up to 2 MB, starting like its type.</summary>
public static class CoverImageRules
{
    public const long MaximumSizeBytes = 2 * 1024 * 1024;

    public static bool IsSizeValid(long sizeBytes) => sizeBytes is >= 1 and <= MaximumSizeBytes;

    /// <summary>The type read from the picture itself, not from what the sender says it is; null when it is none of the accepted ones.</summary>
    public static string? TypeOf(byte[] data) => PictureType.Of(data);

    /// <summary>The first bytes of a PNG, JPEG or WebP image, as its type says it is.</summary>
    public static bool HasSignature(byte[] data, string contentType) => PictureType.Of(data) == contentType;
}
