using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The name of a category.</summary>
public static class CategoryName
{
    public const int MaximumLength = 80;

    /// <summary>The name as it is kept, without spaces around it and cut where it no longer fits; null when there is none.</summary>
    public static string? Of(string? name) =>
        name?.Trim() is { Length: > 0 } kept ? kept.UpTo(MaximumLength) : null;
}
