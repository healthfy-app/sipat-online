using System.Net.Mail;
using System.Text.RegularExpressions;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>The sizes and the values a quote of the site may have; the site's own form keeps inside them.</summary>
public static partial class QuoteRequestRules
{
    public const int NameLength = 120;
    public const int EmailLength = 200;
    public const int CompanyLength = 200;
    public const int CnpjLength = 20;
    public const int NumberLength = 60;
    public const int DeliveryLength = 10;
    public const int OriginLength = 20;
    public const int MaxPeople = 100_000;
    public const decimal MaxValue = 10_000_000m;

    /// <summary>How long a quote holds its price, in days: the same the site writes on the PDF (quote.ts).</summary>
    public const int ValidDays = 30;

    /// <summary>The file in the visitor's downloads, or the quote in their e-mail with the file attached.</summary>
    public static readonly IReadOnlySet<string> Deliveries = new HashSet<string>(StringComparer.Ordinal) { "pdf", "email" };

    /// <summary>
    /// How a quote asked by e-mail is kept when a ceiling held the e-mail back: the operation reads that it did not leave.
    /// No visitor sends it.
    /// </summary>
    public const string HeldDelivery = "email-held";

    /// <summary>A plan of the home page, or the order of the checkout.</summary>
    public static readonly IReadOnlySet<string> Origins = new HashSet<string>(StringComparer.Ordinal) { "planos", "compra" };

    /// <summary>
    /// The quote SIPAT Online signs and sends has a price of its own table, and a number with nothing but letters, digits
    /// and hyphens: the door is open to anyone, and what came in it goes out on our letterhead.
    /// </summary>
    public static bool IsOurs(CompanyPlan plan, int people, decimal value, string number) =>
        PlanPrices.Of(plan, people) == (people, value) && number.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');

    public static bool IsEmail(string email) =>
        email.Length <= EmailLength && !email.Any(char.IsWhiteSpace) && MailAddress.TryCreate(email, out var address) &&
        address.Address == email && address.Host.Contains('.', StringComparison.Ordinal);

    /// <summary>
    /// Whether a text could be read as an address, of a site or of an e-mail: a dot with a letter or digit before it and at least two after,
    /// "://", "@", "www", or a character nobody sees. The name and the company of a quote are kept as they came; the e-mail
    /// signed by SIPAT Online does not repeat one of these, where a mail program would make it a link of ours.
    /// </summary>
    public static bool ReadsAsAddress(string text) => Address().IsMatch(text);

    /// <summary>A CNPJ as typed, with or without its punctuation: it goes into the PDF, so nothing else is taken in its place.</summary>
    public static bool IsCnpjShaped(string text) => Cnpj().IsMatch(text);

    [GeneratedRegex(@"://|@|www|[\p{L}\p{N}][.\u3002\uFF0E\uFF61][\p{L}\p{N}]{2}|[\p{Cc}\p{Cf}]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Address();

    [GeneratedRegex(@"^[0-9A-Z]{2}\.?[0-9A-Z]{3}\.?[0-9A-Z]{3}/?[0-9A-Z]{4}-?[0-9]{2}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Cnpj();

    /// <summary>"ana+1@empresa.com" arrives where "ana@empresa.com" does: for a ceiling they are one mailbox.</summary>
    public static string Mailbox(string email)
    {
        var at = email.LastIndexOf('@');
        var plus = email.IndexOf('+', StringComparison.Ordinal);
        return plus > 0 && plus < at ? string.Concat(email.AsSpan(0, plus), email.AsSpan(at)) : email;
    }

    /// <summary>Empty becomes null, and the rest is trimmed.</summary>
    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
