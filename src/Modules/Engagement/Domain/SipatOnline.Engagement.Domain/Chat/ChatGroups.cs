namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>How the groups of a company's chat are named on the way in and out.</summary>
public static class ChatGroups
{
    /// <summary>The general group: everyone of the company is in it.</summary>
    public const string General = "geral";

    /// <summary>Every group at once, when the operation exports.</summary>
    public const string All = "todos";

    public const string GeneralName = "Geral";
    public const string UnitName = "Unidade";
    public const string AllNames = "Todos";

    /// <summary>The group asked for: the general one (null unit), or a unit; false when it reads as neither.</summary>
    public static bool TryRead(string? group, out Guid? unit)
    {
        unit = null;
        if (string.Equals(group, General, StringComparison.OrdinalIgnoreCase)) return true;
        if (!Guid.TryParse(group, out var id)) return false;
        unit = id;
        return true;
    }

    public static string Key(Guid? unit) => unit?.ToString("D") ?? General;

    /// <summary>How people read the group: the general one, or its unit by name; one that is gone is still a unit.</summary>
    public static string NameOf(Guid? unit, IReadOnlyDictionary<Guid, string> units) =>
        unit is { } id ? units.GetValueOrDefault(id, UnitName) : GeneralName;
}
