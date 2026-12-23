namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The description of a training of the catalog, or of one of its lessons.</summary>
public static class CourseDescription
{
    public const int MaximumLength = 2000;

    /// <summary>The description as it is kept, without spaces around it; null when there is none.</summary>
    public static string? Of(string? description) => string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    /// <summary>Whether what <see cref="Of"/> gave fits.</summary>
    public static bool Fits(string? kept) => kept is not { Length: > MaximumLength };
}
