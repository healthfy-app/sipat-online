using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>The ceilings of the quotes' e-mails, as <see cref="QuoteCeilingOptions"/> sets them, kept in this server's memory like the boletos'.</summary>
public sealed partial class QuoteMailCeiling(IOptions<QuoteCeilingOptions> options, TimeProvider clock, ILogger<QuoteMailCeiling> logger) : IQuoteMailCeiling
{
    private readonly SiteCeiling visitors = new(clock);
    private readonly SiteCeiling notices = new(clock);

    public bool TryTake(string mailbox)
    {
        var terms = options.Value;
        if (visitors.Take(mailbox, terms.Ceiling, terms.CeilingEach, terms.CeilingEvery) is not null) return true;
        // the mailbox is not written: it is somebody's address
        if (visitors.Taken >= terms.Ceiling) LogSiteFull(logger, terms.Ceiling);
        else LogMailboxFull(logger, terms.CeilingEach);
        return false;
    }

    public bool TryTakeNotice()
    {
        var terms = options.Value;
        if (notices.Take(null, terms.NoticeCeiling, terms.NoticeCeiling, terms.CeilingEvery) is not null) return true;
        LogNoticesFull(logger, terms.NoticeCeiling);
        return false;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Orçamento guardado sem e-mail ao visitante: o site chegou ao teto de {Most} por período.")]
    private static partial void LogSiteFull(ILogger logger, int most);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Orçamento guardado sem e-mail ao visitante: o destinatário chegou ao teto de {Most} por período.")]
    private static partial void LogMailboxFull(ILogger logger, int most);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Orçamento guardado sem aviso à operação: o teto de {Most} avisos por período foi atingido.")]
    private static partial void LogNoticesFull(ILogger logger, int most);
}
