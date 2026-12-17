namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The sizes and the forms of what an order carries; the site's own form keeps inside them.</summary>
public static class SiteOrderRules
{
    public const int CnpjLength = 14;
    public const int PhoneLength = 20;
    public const int ChargeIdLength = 80;
    public const int AddressLength = 500;
    public const int PixCodeLength = 1_000;
    public const int BoletoLineLength = 60;

    private static readonly int[] Weights = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    /// <summary>The 14 characters without the punctuation, or null when the two check digits do not match. Letters count since 2026.</summary>
    public static string? Cnpj(string? value)
    {
        var text = new string([.. (value ?? string.Empty).ToUpperInvariant().Where(char.IsAsciiLetterOrDigit)]);
        if (text.Length != CnpjLength || !text[12..].All(char.IsAsciiDigit) || text.Distinct().Count() == 1) return null;
        return Digit(text[..12]) == text[12] - '0' && Digit(text[..13]) == text[13] - '0' ? text : null;
    }

    /// <summary>The digits of a Brazilian phone with its area code, or null.</summary>
    public static string? Phone(string? value)
    {
        var digits = new string([.. (value ?? string.Empty).Where(char.IsAsciiDigit)]);
        return digits.Length is 10 or 11 ? digits : null;
    }

    private static int Digit(string text)
    {
        var offset = Weights.Length - text.Length;
        var rest = text.Select((character, index) => (character - '0') * Weights[offset + index]).Sum() % 11;
        return rest < 2 ? 0 : 11 - rest;
    }
}
