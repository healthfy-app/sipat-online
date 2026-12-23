namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The name of a video in the library.</summary>
public static class VideoTitle
{
    public const int MaximumLength = 200;

    /// <summary>The name as it is kept, without spaces around it; null when there is none or it is too long.</summary>
    public static string? Of(string? title) => title?.Trim() is { Length: >= 1 and <= MaximumLength } kept ? kept : null;
}
