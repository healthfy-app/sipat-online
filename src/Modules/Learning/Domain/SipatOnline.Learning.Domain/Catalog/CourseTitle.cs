namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The name of a training of the catalog, of each of its lessons, and of a video inside it.</summary>
public static class CourseTitle
{
    public const int MaximumLength = 200;

    private const string CopySuffix = " (cópia)";

    /// <summary>The name as it is kept, without spaces around it; null when there is none or it is too long.</summary>
    public static string? Of(string? title) => title?.Trim() is { Length: >= 1 and <= MaximumLength } kept ? kept : null;

    /// <summary>The name of a copy: the source's, cut so that saying it is a copy still fits.</summary>
    public static string OfCopy(string source) =>
        (source.Length + CopySuffix.Length > MaximumLength ? source[..(MaximumLength - CopySuffix.Length)] : source) + CopySuffix;
}
