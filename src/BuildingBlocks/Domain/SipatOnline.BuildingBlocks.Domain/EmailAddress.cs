using System.Net.Mail;

namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>What is taken as somebody's e-mail, wherever it is typed: what one place takes, every other one can write to.</summary>
public static class EmailAddress
{
    /// <summary>
    /// Whether a text is one address and nothing else: no space, no name beside it, and a domain with a dot in the middle. It
    /// is also one that what sends the e-mails can use, which refuses "ana,lima@empresa.com" and two dots together.
    /// </summary>
    public static bool IsOne(string text) =>
        !text.Any(char.IsWhiteSpace) && MailAddress.TryCreate(text, out var address) && address.Address == text &&
        address.Host.Contains('.', StringComparison.Ordinal) && !address.Host.EndsWith('.');
}
