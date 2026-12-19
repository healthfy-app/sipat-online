namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The sizes and the forms of what an order carries; the site's own form keeps inside them.</summary>
public static class SiteOrderRules
{
    public const int CnpjLength = Domain.Tenants.Cnpj.Length;
    public const int PhoneLength = 20;
    public const int ChargeIdLength = 80;
    public const int AddressLength = 500;
    public const int PixCodeLength = 1_000;
    public const int BoletoLineLength = 60;

    /// <summary>The 14 characters without the punctuation, or null when the two check digits do not match. Letters count since 2026.</summary>
    public static string? Cnpj(string? value) => Domain.Tenants.Cnpj.Normalize(value);

    /// <summary>The digits of a Brazilian phone with its area code, or null.</summary>
    public static string? Phone(string? value)
    {
        var digits = new string([.. (value ?? string.Empty).Where(char.IsAsciiDigit)]);
        return digits.Length is 10 or 11 ? digits : null;
    }
}
