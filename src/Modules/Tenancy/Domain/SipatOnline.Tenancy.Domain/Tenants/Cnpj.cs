using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>A Brazilian company registration: 14 characters without punctuation, the last two its check digits. Letters count since 2026.</summary>
public sealed record Cnpj
{
    public const int Length = 14;

    private static readonly int[] Weights = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    private Cnpj(string value) => Value = value;

    public string Value { get; }

    public static Result<Cnpj> Create(string? value) =>
        Normalize(value) is { } text ? Result<Cnpj>.Success(new Cnpj(text)) : Result<Cnpj>.Failure(TenantErrors.CnpjInvalid);

    /// <summary>The 14 characters without the punctuation, or null when the two check digits do not match.</summary>
    public static string? Normalize(string? value)
    {
        var text = new string([.. (value ?? string.Empty).ToUpperInvariant().Where(char.IsAsciiLetterOrDigit)]);
        if (text.Length != Length || !text[12..].All(char.IsAsciiDigit) || text.Distinct().Count() == 1) return null;
        return Digit(text[..12]) == text[12] - '0' && Digit(text[..13]) == text[13] - '0' ? text : null;
    }

    private static int Digit(string text)
    {
        var offset = Weights.Length - text.Length;
        var rest = text.Select((character, index) => (character - '0') * Weights[offset + index]).Sum() % 11;
        return rest < 2 ? 0 : 11 - rest;
    }
}
