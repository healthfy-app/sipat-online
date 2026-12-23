using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>What a visitor is told when the site has no quote left to send by e-mail for now.</summary>
public static class QuoteErrors
{
    public static DomainError Crowded { get; } =
        new("quote.email.crowded", "Muitos orçamentos foram enviados por e-mail agora há pouco. Tente de novo mais tarde ou baixe o PDF.", ErrorKind.TooManyRequests);
}
