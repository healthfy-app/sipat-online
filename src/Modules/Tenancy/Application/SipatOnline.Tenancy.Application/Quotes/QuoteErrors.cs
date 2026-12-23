using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// What a visitor is told when a quote of the site is not taken for what it would put in an e-mail signed by SIPAT Online:
/// somebody else's address, or more e-mails than one address or the site may get.
/// </summary>
public static class QuoteErrors
{
    public static DomainError NameHasAddress { get; } =
        new("quote.name.address", "Escreva só o seu nome, sem endereço de site.");

    public static DomainError CompanyHasAddress { get; } =
        new("quote.company.address", "Escreva só o nome da empresa, sem endereço de site.");

    public static DomainError Crowded { get; } =
        new("quote.email.crowded", "Muitos orçamentos foram enviados por e-mail agora há pouco. Tente de novo mais tarde ou baixe o PDF.", ErrorKind.TooManyRequests);
}
