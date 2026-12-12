using System.Net;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>What the pieces of the page share.</summary>
internal static class MailMarkup
{
    /// <summary>A text as the page can carry it: whatever a buyer typed stays text, never markup.</summary>
    public static string Text(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
