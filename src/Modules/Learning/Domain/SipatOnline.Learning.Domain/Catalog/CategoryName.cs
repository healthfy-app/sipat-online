namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The name of a category.</summary>
public static class CategoryName
{
    public const int MaximumLength = 80;

    /// <summary>The name as it is kept, without spaces around it and cut where it no longer fits; null when there is none.</summary>
    public static string? Of(string? name) =>
        name?.Trim() is not { Length: > 0 } kept ? null : kept.Length > MaximumLength ? kept[..MaximumLength] : kept;
}
