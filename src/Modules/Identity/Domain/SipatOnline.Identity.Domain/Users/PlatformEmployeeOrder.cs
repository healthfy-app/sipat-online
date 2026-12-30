namespace SipatOnline.Identity.Domain.Users;

/// <summary>The order of the list of a company's people: a column and its direction.</summary>
public sealed record PlatformEmployeeOrder(PlatformEmployeeColumn Column, bool Descending)
{
    /// <summary>Unasked, who went furthest comes first.</summary>
    public static PlatformEmployeeOrder Furthest { get; } = new(PlatformEmployeeColumn.Progress, true);

    /// <summary>Progress and level are counted from other records, so the whole list is read to be put in their order.</summary>
    public bool IsCounted => Column is PlatformEmployeeColumn.Progress or PlatformEmployeeColumn.Level;

    /// <summary>The order as the address asks for it; null when the column is not one of the list's.</summary>
    public static PlatformEmployeeOrder? Asked(string? column, bool? descending)
    {
        if (string.IsNullOrWhiteSpace(column)) return Furthest;
        return Enum.TryParse<PlatformEmployeeColumn>(column, ignoreCase: true, out var found) && Enum.IsDefined(found) && !int.TryParse(column, out _)
            ? new PlatformEmployeeOrder(found, descending ?? false)
            : null;
    }
}
