namespace SipatOnline.Infrastructure.Persistence;

/// <summary>What someone typed in a search box, as an ILIKE reads it: that text anywhere, in capitals or not.</summary>
public static class SearchPattern
{
    /// <summary>What goes before a sign the pattern would read as its own, for the sign to be looked for as it was typed.</summary>
    public const string Escape = "\\";

    public static string Containing(string typed)
    {
        var text = typed.Trim();
        foreach (var sign in new[] { Escape, "%", "_" }) text = text.Replace(sign, Escape + sign, StringComparison.Ordinal);
        return $"%{text}%";
    }
}
