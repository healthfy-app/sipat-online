namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>What the operation pastes from the gateway's panel: an id, a secret, a token.</summary>
internal static class PastedWord
{
    private const int Longest = 500;

    /// <summary>What was pasted, without the spaces around it; null when it is empty, too long or not one printable word.</summary>
    public static string? Of(string? value)
    {
        var text = value?.Trim();
        return text is { Length: > 0 and <= Longest } && text.All(character => character is > ' ' and < '\x7f') ? text : null;
    }
}
