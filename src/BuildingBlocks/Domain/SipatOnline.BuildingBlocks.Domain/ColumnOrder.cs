namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>The order of a list: one of its columns and the direction. Every list that is read a page at a time has one, so a title of the table puts the whole list in order.</summary>
public sealed record ColumnOrder<TColumn>(TColumn Column, bool Descending)
    where TColumn : struct, Enum
{
    /// <summary>
    /// The order an address asks for, this one being the list's own when it names no column; null when the column is
    /// not one of the list's. A column asked without a direction starts from the smallest.
    /// </summary>
    public ColumnOrder<TColumn>? Or(string? column, bool? descending)
    {
        if (string.IsNullOrWhiteSpace(column)) return this;
        return !int.TryParse(column, out _) && Enum.TryParse<TColumn>(column, ignoreCase: true, out var found) && Enum.IsDefined(found)
            ? new ColumnOrder<TColumn>(found, descending ?? false)
            : null;
    }
}
