using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>What both pages of the quote say, already in words: the dates in Brasília's hour, the people, the ways to pay and who to talk to.</summary>
internal sealed record QuoteSheet(QuoteRequest Request, DateTimeOffset Issued, string Ways, string Site, string Mail, string Whatsapp, Func<CompanyPlan, string> BuyPage)
{
    /// <summary>Who issues it and what it sells, at the head of both pages.</summary>
    public const string Issuer = "SIPAT Online";
    public const string Offer = "Plataforma on-line para a SIPAT da sua empresa";

    /// <summary>Beside the last day of its price, at the head of both pages.</summary>
    public const string ValidLabel = "Válido até";

    /// <summary>What the document is, by the number the buyer quotes back.</summary>
    public string Title { get; } = $"Orçamento nº {Request.Number}";

    public string People { get; } = $"até {Number(Request.People)} pessoas";

    public string ValidUntil { get; } = Day(Issued.AddDays(QuoteRequestRules.ValidDays));

    public string IssuedOn { get; } = Day(Issued);

    /// <summary>The site without its scheme, as it is written on paper.</summary>
    public string Host { get; } = Bare(Site);

    public string Contacts { get; } = $"WhatsApp {Whatsapp} · {Mail}";

    public static string Bare(string address) =>
        address.IndexOf("://", StringComparison.Ordinal) is var at and >= 0 ? address[(at + 3)..] : address;

    public static string Number(int value) => value.ToString("N0", Portuguese.Culture);

    /// <summary>With a plain space after "R$", which every font has.</summary>
    public static string Money(decimal value) => OrderWords.Money(value).Replace(' ', ' ');

    private static string Day(DateTimeOffset at) => at.ToString("dd/MM/yyyy", Portuguese.Culture);
}
