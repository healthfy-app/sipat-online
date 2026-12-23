using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>The ceiling of the quotes by e-mail, as <see cref="QuoteCeilingOptions"/> sets it, kept in this server's memory like the boletos'.</summary>
public sealed partial class QuoteMailCeiling(IOptions<QuoteCeilingOptions> options, TimeProvider clock, ILogger<QuoteMailCeiling> logger) : IQuoteMailCeiling
{
    private readonly SiteCeiling ceiling = new(clock);

    public bool TryTake(string recipient)
    {
        var terms = options.Value;
        if (ceiling.Take(Mailbox(recipient), terms.Ceiling, terms.CeilingEach, terms.CeilingEvery) is not { } all) return false;
        if (all == terms.Ceiling) LogReached(logger, all);
        return true;
    }

    /// <summary>"ana+1@empresa.com" arrives where "ana@empresa.com" does: they count as one.</summary>
    private static string Mailbox(string recipient)
    {
        var at = recipient.LastIndexOf('@');
        var plus = recipient.IndexOf('+', StringComparison.Ordinal);
        return plus > 0 && plus < at ? string.Concat(recipient.AsSpan(0, plus), recipient.AsSpan(at)) : recipient;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "O site chegou ao teto de {Most} orçamentos por e-mail neste período: até ele acabar, nenhum outro é enviado.")]
    private static partial void LogReached(ILogger logger, int most);
}
