using System.Text;
using System.Text.RegularExpressions;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// What somebody typed in a search box, as the database looks for it: the words, found with their accents or without them and
/// in any case, and the digits of a CNPJ or of a telephone typed with its dots.
/// </summary>
/// <param name="Words">An expression every character of which stands for itself, so nothing typed is a command.</param>
/// <param name="Digits">Null when what was typed is not a number.</param>
/// <param name="OrderEnd">The end of an order's number, typed alone or after its day; null when it cannot be one.</param>
public sealed partial record TypedSearch(string Words, string? Digits, string? OrderEnd)
{
    /// <summary>The letters that are one and the same for whoever searches.</summary>
    private static readonly string[] Same = ["aáàâãä", "cç", "eéèêë", "iíìîï", "nñ", "oóòôõö", "uúùûü"];

    /// <summary>Null when nothing was typed: then everything is found.</summary>
    public static TypedSearch? Of(string? typed)
    {
        if (string.IsNullOrWhiteSpace(typed)) return null;
        var text = typed.Trim().Normalize();
        var digits = Number().IsMatch(text) ? new string([.. text.Where(char.IsAsciiDigit)]) : string.Empty;
        var end = OrderNumber().Match(text);
        return new TypedSearch(
            string.Concat(text.EnumerateRunes().Where(rune => !Rune.IsControl(rune)).Select(Letter)),
            digits.Length == 0 ? null : digits,
            end.Success ? end.Groups[1].Value.ToLowerInvariant() : null);
    }

    private static string Letter(Rune rune)
    {
        var letter = Rune.ToLowerInvariant(rune).ToString();
        if (Array.Find(Same, letters => letters.Contains(letter, StringComparison.Ordinal)) is { } same) return $"[{same}{same.ToUpperInvariant()}]";
        return Rune.IsLetterOrDigit(rune) || rune.Value == '_' ? rune.ToString() : $"\\{rune}";
    }

    [GeneratedRegex(@"^[\d\s./()-]{3,}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Number();

    [GeneratedRegex(@"^(?:[0-9]{8}-)?([0-9A-Fa-f]{4,8})\z", RegexOptions.CultureInvariant)]
    private static partial Regex OrderNumber();
}
