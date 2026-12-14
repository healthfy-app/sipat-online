using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The ceiling of the cards, as <see cref="PicPayOptions"/> sets it.</summary>
public sealed partial class CardCeiling(IOptions<PicPayOptions> options, TimeProvider clock, ILogger<CardCeiling> logger) : ICardCeiling
{
    private readonly SiteCeiling ceiling = new(clock);

    public bool TryTake(string? address)
    {
        var terms = options.Value;
        if (ceiling.Take(address, terms.CardCeiling, terms.CardCeilingEach, terms.CardCeilingEvery) is not { } all) return false;
        // once for each stretch of time: from here on no buyer of the site pays by card, and it may be somebody testing cards
        if (all == terms.CardCeiling) LogReached(logger, all);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "O site chegou ao teto de {Most} cartões neste período: até ele acabar, nenhum outro é aceito.")]
    private static partial void LogReached(ILogger logger, int most);
}
