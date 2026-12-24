using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Users;

/// <summary>How what a person's record says is written, whether it was typed or came in a spreadsheet.</summary>
public static class ProfileText
{
    public const int MaximumRegistrationLength = 64;
    public const int MaximumEmailLength = 256;

    public const string ScientificNotationMessage =
        "A matrícula veio em notação científica (ex.: 1,23E+10). No Excel, formate a coluna como Texto e exporte de novo.";

    private static readonly HashSet<string> Particles = ["da", "de", "do", "das", "dos", "e"];

    private static readonly Regex ScientificNotation = new(@"^\d+([.,]\d+)?[eE][+-]?\d+$", RegexOptions.CultureInvariant);

    /// <summary>A number Excel wrote as <c>1,23E+10</c>: the digits it stood for are already lost, so it must be exported again as text.</summary>
    public static bool IsScientificNotation(string? value) =>
        !string.IsNullOrWhiteSpace(value) && ScientificNotation.IsMatch(value.Trim());

    /// <summary>A text with one space between its words, and none around them.</summary>
    public static string Tidy(string? value) => string.Join(' ', Words(value));

    /// <summary>
    /// A name that came all in capitals or all in small letters (a spreadsheet export) gets its capitals. One typed with
    /// both was written with care ("E2E Participante", "McDonald"): only its spaces are tidied.
    /// </summary>
    public static string PersonName(string value)
    {
        var words = Words(value);
        if (value.Any(char.IsUpper) && value.Any(char.IsLower)) return string.Join(' ', words);
        for (var i = 0; i < words.Length; i++)
        {
            var lower = words[i].ToLowerInvariant();
            words[i] = i > 0 && Particles.Contains(lower) ? lower : Capitalize(lower);
        }

        return string.Join(' ', words);
    }

    public static Result<OptionalText> RegistrationNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<OptionalText>.Success(new OptionalText(null));
        }

        if (IsScientificNotation(value))
        {
            return Result<OptionalText>.Failure(
                UserErrors.RegistrationInvalidBecause(ScientificNotationMessage));
        }

        var cleaned = new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (cleaned.Length == 0 || cleaned.Length > MaximumRegistrationLength)
        {
            return Result<OptionalText>.Failure(
                UserErrors.RegistrationInvalid);
        }

        return Result<OptionalText>.Success(new OptionalText(cleaned));
    }

    public static Result<OptionalText> Phone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<OptionalText>.Success(new OptionalText(null));
        }

        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());
        if ((digits.Length is 12 or 13) && digits.StartsWith("55", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }

        if (digits.Length is not (10 or 11))
        {
            return Result<OptionalText>.Failure(
                UserErrors.PhoneInvalid);
        }

        return Result<OptionalText>.Success(new OptionalText(digits));
    }

    public static Result<OptionalText> Email(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<OptionalText>.Success(new OptionalText(null));
        }

        var email = value.Trim().ToLowerInvariant();
        var at = email.IndexOf('@');
        var valid = email.Length <= MaximumEmailLength
            && at > 0
            && at == email.LastIndexOf('@')
            && !email.Any(char.IsWhiteSpace);
        if (valid)
        {
            var domain = email[(at + 1)..];
            var dot = domain.LastIndexOf('.');
            valid = dot > 0 && dot < domain.Length - 1;
        }

        return valid
            ? Result<OptionalText>.Success(new OptionalText(email))
            : Result<OptionalText>.Failure(
                UserErrors.EmailInvalid);
    }

    public static string CatalogKey(string value) => Tidy(RemoveAccents(value).ToUpperInvariant());

    public static string LoginCandidate(string personName)
    {
        var words = PersonName(personName).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return string.Empty;
        }

        var parts = new List<string> { Slug(words[0]) };
        if (words.Length > 1)
        {
            parts.Add(Slug(words[^1]));
        }

        return string.Join('.', parts.Where(p => p.Length > 0));
    }

    private static string[] Words(string? value) => (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static string Slug(string word) =>
        new(RemoveAccents(word).ToLowerInvariant().Where(c => char.IsAsciiLetterOrDigit(c)).ToArray());

    private static string Capitalize(string lower)
    {
        var chars = lower.ToCharArray();
        var atStart = true;
        for (var i = 0; i < chars.Length; i++)
        {
            if (atStart && char.IsLetter(chars[i]))
            {
                chars[i] = char.ToUpperInvariant(chars[i]);
            }

            atStart = chars[i] is '-' or '\'' or '’';
        }

        return new string(chars);
    }

    private static string RemoveAccents(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
