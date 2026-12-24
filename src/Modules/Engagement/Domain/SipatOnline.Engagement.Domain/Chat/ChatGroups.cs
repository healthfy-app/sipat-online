namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>How the groups of a company's chat are asked for and answered; what people read is <see cref="ChatGroupNames"/>.</summary>
public static class ChatGroups
{
    /// <summary>The general group: everyone of the company is in it.</summary>
    public const string General = "geral";

    /// <summary>Every group at once, when the operation exports.</summary>
    public const string All = "todos";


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
}
