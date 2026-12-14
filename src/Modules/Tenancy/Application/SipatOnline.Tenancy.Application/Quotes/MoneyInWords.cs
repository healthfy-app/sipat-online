namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// Whole reais in words, as a quote for a purchasing department writes the total: 1186 is "mil cento e oitenta e seis
/// reais". "E" joins the thousands to what follows when that is below a hundred or a round hundred (mil e sessenta). Up to
/// 999.999 and without cents; anything else says nothing. The site has the same rule (src/Site/src/quote/words.ts).
/// </summary>
public static class MoneyInWords
{
    private static readonly string[] Units =
    [
        "", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove", "dez", "onze", "doze", "treze", "quatorze",
        "quinze", "dezesseis", "dezessete", "dezoito", "dezenove",
    ];

    private static readonly string[] Tens = ["", "", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa"];

    private static readonly string[] Hundreds =
        ["", "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos"];

    public static string Of(decimal value)
    {
        if (value != decimal.Truncate(value) || value is < 1 or > 999_999) return string.Empty;
        var whole = (int)value;
        var (thousands, rest) = (whole / 1000, whole % 1000);
        var head = thousands switch { 0 => "", 1 => "mil", _ => $"{BelowThousand(thousands)} mil" };
        var tail = rest == 0 ? "" : BelowThousand(rest);
        var joint = head.Length == 0 || tail.Length == 0 ? "" : rest < 100 || rest % 100 == 0 ? " e " : " ";
        return $"{head}{joint}{tail} {(whole == 1 ? "real" : "reais")}";
    }

    private static string BelowThousand(int value)
    {
        if (value == 100) return "cem";
        var rest = value % 100;
        string[] parts = rest < 20 ? [Hundreds[value / 100], Units[rest]] : [Hundreds[value / 100], Tens[rest / 10], Units[rest % 10]];
        return string.Join(" e ", parts.Where(part => part.Length > 0));
    }
}
