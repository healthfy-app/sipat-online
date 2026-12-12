using System.Security.Cryptography;
using System.Text;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The key of a link: 15 drawn characters (75 bits), so it cannot be guessed, without the letters that are taken for one
/// another when read from a poster. The company may write its own instead (6 to 20 letters and numbers, as SEGURANCA2026):
/// easier to say aloud, and it still only lets someone ask to sign up. Whoever types it may use capitals or not, with or
/// without the dashes, and O, I and L are read as 0, 1 and 1, so a key on a poster is never typed wrong.
/// </summary>
public static class SignupKey
{
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    public const int Length = 15;
    public const int MinimumLength = 6;
    public const int MaximumLength = 20;

    public static string Generate() => RandomNumberGenerator.GetString(Alphabet, Length);

    /// <summary>What was typed as the key it stands for, or null when it cannot be one.</summary>
    public static string? Normalize(string? typed)
    {
        if (typed is null || typed.Length > 64) return null;
        var key = new StringBuilder(MaximumLength);
        foreach (var character in typed)
        {
            if (character is '-' or '–' or '—' or ' ') continue;
            var letter = char.ToUpperInvariant(character) switch { 'O' => '0', 'I' or 'L' => '1', var other => other };
            // U is never drawn (it is read as V), but a key the company writes may have it
            if (!(Alphabet.Contains(letter) || letter == 'U') || key.Length == MaximumLength) return null;
            key.Append(letter);
        }

        return key.Length >= MinimumLength ? key.ToString() : null;
    }

    /// <summary>
    /// The key a company wrote, as it will be printed (capitals, its own dashes kept), or null when it cannot be one: only
    /// letters without accents, numbers and dashes, 6 to 20 of them besides the dashes.
    /// </summary>
    public static string? Chosen(string? typed)
    {
        if (typed is null) return null;
        var kept = string.Join('-', typed.Trim().ToUpperInvariant().Split([' ', '-', '–', '—'], StringSplitOptions.RemoveEmptyEntries));
        return kept.All(character => char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character) || character == '-') && Normalize(kept) is not null ? kept : null;
    }

    public static string Hash(string key) => Sha256("sipat-signup-key:" + key);

    /// <summary>The key as it is read: a drawn one in three groups of five, one the company wrote as it wrote it.</summary>
    public static string Shown(string key) => key.Length == Length && key.All(character => Alphabet.Contains(character))
        ? $"{key[..5]}-{key[5..10]}-{key[10..]}" : key;

    /// <summary>Hash of the receipt a device drew (32 bytes in base64url), or null when it is not one.</summary>
    public static string? ReceiptHash(string? receipt) =>
        receipt is { Length: >= 40 and <= 64 } && receipt.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')
            ? Sha256("sipat-signup-receipt:" + receipt) : null;

    private static string Sha256(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}
