using System.Net.Mail;

namespace SipatOnline.Tenancy.Domain.Contacts;

/// <summary>
/// What is taken as somebody's name, e-mail and telephone, wherever they are asked: a quote, an order, a request to be a
/// partner, a letter of the operation. The columns that keep them have these lengths.
/// </summary>
public static class ContactRules
{
    public const int NameLength = 120;
    public const int EmailLength = 200;
    public const int PhoneLength = 20;

    /// <summary>The name without the spaces around it, or null when there is none or it does not fit.</summary>
    public static string? Name(string? value) => value?.Trim() is { Length: > 0 and <= NameLength } name ? name : null;

    /// <summary>The e-mail in small letters, as it is kept, or null when it is none.</summary>
    public static string? Email(string? value) => value?.Trim().ToLowerInvariant() is { } email && IsEmail(email) ? email : null;

    /// <summary>Whether a text is one e-mail and nothing else: no spaces, no name beside it, and a domain with a dot.</summary>
    public static bool IsEmail(string email) =>
        email.Length <= EmailLength && !email.Any(char.IsWhiteSpace) && MailAddress.TryCreate(email, out var address) &&
        address.Address == email && address.Host.Contains('.', StringComparison.Ordinal);

    /// <summary>The digits of a Brazilian phone with its area code, or null.</summary>
    public static string? Phone(string? value)
    {
        var digits = new string([.. (value ?? string.Empty).Where(char.IsAsciiDigit)]);
        return digits.Length is 10 or 11 ? digits : null;
    }
}
