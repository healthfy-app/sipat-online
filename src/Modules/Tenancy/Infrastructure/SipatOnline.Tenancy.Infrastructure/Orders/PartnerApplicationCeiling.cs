using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The ceiling of the partner applications, as <see cref="PartnerApplicationOptions"/> sets it, kept in this server's memory like the boletos'.</summary>
public sealed partial class PartnerApplicationCeiling(
    IOptions<PartnerApplicationOptions> options,
    TimeProvider clock,
    ILogger<PartnerApplicationCeiling> logger) : IPartnerApplicationCeiling
{
    private readonly SiteCeiling ceiling = new(clock);

    public bool TryTake()
    {
        var terms = options.Value;
        // one count for the whole site: the route already limits each address
        if (ceiling.Take(null, terms.Ceiling, terms.Ceiling, terms.CeilingEvery) is not { } all) return false;
        if (all == terms.Ceiling) LogReached(logger, all);
        return true;
    }

    public void GiveBack() => ceiling.GiveBack(null);

    [LoggerMessage(Level = LogLevel.Warning, Message = "O site chegou ao teto de {Most} pedidos de parceria neste período: até ele acabar, nenhum outro entra.")]
    private static partial void LogReached(ILogger logger, int most);
}
