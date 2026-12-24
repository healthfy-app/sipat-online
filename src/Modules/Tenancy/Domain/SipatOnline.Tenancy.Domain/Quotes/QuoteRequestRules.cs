using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace SipatOnline.Tenancy.Domain.Quotes;

/// <summary>The sizes and the values a quote of the site may have; the site's own form keeps inside them.</summary>
public static partial class QuoteRequestRules
{
    public const int CompanyLength = 200;
    public const int CnpjLength = 20;
    public const int NumberLength = 60;
    public const int DeliveryLength = 10;
    public const int OriginLength = 20;
    public const int MaxPeople = 100_000;
    public const decimal MaxValue = 10_000_000m;

    /// <summary>How long a quote holds its price, in days: the same the site writes on the PDF (quote.ts).</summary>
    public const int ValidDays = 30;

    /// <summary>The quote in the visitor's e-mail, with the file attached.</summary>
    public const string EmailDelivery = "email";

    /// <summary>The file in the visitor's downloads, or the quote in their e-mail.</summary>
    public static readonly IReadOnlySet<string> Deliveries = new HashSet<string>(StringComparer.Ordinal) { "pdf", EmailDelivery };

    /// <summary>
    /// A quote asked by e-mail whose e-mail did not leave: a ceiling held it back, and the quote is kept so, or the mail
    /// server refused it to the last try, and the operation's list says so. No visitor sends it.
    /// </summary>
    public const string HeldDelivery = "email-held";

    /// <summary>A plan of the home page, or the order of the checkout.</summary>
    public static readonly IReadOnlySet<string> Origins = new HashSet<string>(StringComparer.Ordinal) { "planos", "compra" };

    /// <summary>
    /// Whether the e-mail signed by SIPAT Online may write a name or a company as it came. It does not repeat what reads as
    /// an address or a telephone, which a mail program turns into a link of ours: the quote keeps both as they were typed.
    /// </summary>
    public static bool IsRepeatable(string text) => !Address().IsMatch(text) && !Telephone().IsMatch(text);

    /// <summary>Whether the company may go into the quote as it was typed; neither its name nor its CNPJ has to be there.</summary>
    public static bool TakesCompany(string? name, string? cnpj) => !(name?.Length > CompanyLength) && (cnpj is null || IsCnpjShaped(cnpj));

    public static bool TakesFigures(int people, decimal value, string number) =>
        people is >= 1 and <= MaxPeople && value is >= 0 and <= MaxValue && number.Length <= NumberLength;

    /// <summary>Whether a quote of the site leaves so, and from there.</summary>
    public static bool TakesWay([NotNullWhen(true)] string? delivery, [NotNullWhen(true)] string? origin) =>
        delivery is not null && Deliveries.Contains(delivery) && origin is not null && Origins.Contains(origin);

    /// <summary>A CNPJ as typed, with or without its punctuation: it goes into the PDF, so nothing else is taken in its place.</summary>
    public static bool IsCnpjShaped(string text) => Cnpj().IsMatch(text);

    // "://", "@", "www", a character nobody sees, or a dot (or what looks like one) with something before it and two after,
    // whatever that something is: an accent or a symbol beside the dot does not hide the address
    [GeneratedRegex(@"://|@|www|[^\s.][.\u2024\uFE52\u3002\uFF0E\uFF61][^\s.]{2}|[\p{Cc}\p{Cf}]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Address();

    // eight digits or more with no letter between them, as in a telephone (the legal name of a one-person company starts so)
    [GeneratedRegex(@"\p{Nd}(?:[^\p{L}\p{Nd}]*\p{Nd}){7}", RegexOptions.CultureInvariant)]
    private static partial Regex Telephone();

    [GeneratedRegex(@"^[0-9A-Z]{2}\.?[0-9A-Z]{3}\.?[0-9A-Z]{3}/?[0-9A-Z]{4}-?[0-9]{2}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Cnpj();

    /// <summary>
    /// The mailbox an address arrives at, for a ceiling to count it once: "ana+1@empresa.com", "\"ana\"@empresa.com" and
    /// "ana@empresa.com." all arrive where "ana@empresa.com" does.
    /// </summary>
    public static string Mailbox(string email)
    {
        var at = email.LastIndexOf('@');
        if (at < 0) return email;
        var box = email[..at].Replace("\"", string.Empty, StringComparison.Ordinal).Replace("\\", string.Empty, StringComparison.Ordinal);
        var plus = box.IndexOf('+', StringComparison.Ordinal);
        return $"{(plus > 0 ? box[..plus] : box)}@{email[(at + 1)..].TrimEnd('.')}";
    }
}
