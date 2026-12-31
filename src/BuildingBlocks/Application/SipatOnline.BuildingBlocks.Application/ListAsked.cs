using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// What is asked of a list read a page at a time: the stretch, the words looked for and the column of its order, as an
/// address says them. What does not read as one of these asks for nothing, and is never an error.
/// </summary>
public sealed record ListAsked(PageRequest Page, string? Words = null, string? Sort = null, bool? Descending = null)
{
    /// <summary>Nobody looks for more than this; the rest of what was typed is left out.</summary>
    public const int LongestSearch = 100;

    public static ListAsked Of(int? offset, int? limit, string? search, string? sort, bool? descending)
    {
        var words = search?.Trim();
        return new ListAsked(
            new PageRequest(Math.Max(0, offset ?? 0), Math.Clamp(limit ?? PageRequest.MaximumLimit, 1, PageRequest.MaximumLimit)),
            string.IsNullOrEmpty(words) ? null : words[..Math.Min(words.Length, LongestSearch)], sort, descending);
    }

    /// <summary>The order asked for; the list's own when the column is none of its.</summary>
    public ColumnOrder<TColumn> OrderOr<TColumn>(ColumnOrder<TColumn> own) where TColumn : struct, Enum => own.Or(Sort, Descending) ?? own;
}
