namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The name of a training of the catalog, of each of its lessons, and of a video inside it.</summary>
public static class CourseTitle
{
    public const int MaximumLength = 200;

    /// <summary>The name as it is kept, without spaces around it; null when there is none or it is too long.</summary>
    public static string? Of(string? title) => title?.Trim() is { Length: >= 1 and <= MaximumLength } kept ? kept : null;

    /// <summary>The name of a copy, which says it is one however long the source's is.</summary>
    public static string OfCopy(string source) => CopyWords.NameOf(source, MaximumLength);
}
