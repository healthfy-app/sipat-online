using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Draws;

/// <summary>The photo of a prize (1 is the first), as it was sent: PNG, JPEG or WebP.</summary>
public sealed record DrawPhoto(int Prize, byte[] Data, string ContentType)
{
    /// <summary>The screen sends each photo already made small (800 px); ten of them fit in what the proxy takes in one request (2 MB).</summary>
    public const int MaximumBytes = 120_000;

    /// <summary>The photo a prize was sent with, in base64; null when it is too big, or is no picture.</summary>
    public static DrawPhoto? Read(int prize, string base64)
    {
        if (base64.Length > MaximumBytes * 4 / 3 + 4) return null;
        byte[] data;
        try { data = Convert.FromBase64String(base64); }
        catch (FormatException) { return null; }
        return data.Length <= MaximumBytes && PictureType.Of(data) is { } type ? new DrawPhoto(prize, data, type) : null;
    }
}
