namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>How people read the groups of a company's chat.</summary>
public static class ChatGroupNames
{
    public const string General = "Geral";

    /// <summary>A unit that is gone is still a unit.</summary>
    public const string Unit = "Unidade";

    /// <summary>Every group at once, in an export.</summary>
    public const string All = "Todos";

    /// <summary>The general group, or a unit's by the name of the unit.</summary>
    public static string Of(Guid? unit, IReadOnlyDictionary<Guid, string> units) =>
        unit is { } id ? units.GetValueOrDefault(id, Unit) : General;
}
