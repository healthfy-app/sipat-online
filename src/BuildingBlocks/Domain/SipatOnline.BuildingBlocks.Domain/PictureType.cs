namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>The kinds of picture the platform takes, told by their first bytes and never by the name or the type they were sent with.</summary>
public static class PictureType
{
    public const string Png = "image/png", Jpeg = "image/jpeg", Webp = "image/webp";

    /// <summary>The content type of a PNG, a JPEG or a WebP; null for anything else.</summary>
    public static string? Of(ReadOnlySpan<byte> data) =>
        data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) ? Png
        : data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? Jpeg
        : data.Length >= 12 && data.StartsWith("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8) ? Webp
        : null;
}
