using System.Net.Mail;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>The sizes and the values a quote of the site may have; the site's own form keeps inside them.</summary>
public static class QuoteRequestRules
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

    /// <summary>Empty becomes null, and the rest is trimmed.</summary>
    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
