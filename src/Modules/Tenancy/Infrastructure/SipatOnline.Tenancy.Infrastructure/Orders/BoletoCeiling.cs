using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders.Boletos;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The ceiling of the boletos, as <see cref="AsaasOptions"/> sets it.</summary>
public sealed partial class BoletoCeiling(IOptions<AsaasOptions> options, TimeProvider clock, ILogger<BoletoCeiling> logger) : IBoletoCeiling
{
    private readonly SiteCeiling ceiling = new(clock);

    public bool TryTake(string? address)
    {
        var terms = options.Value;
        if (ceiling.Take(address, terms.BoletoCeiling, terms.BoletoCeilingEach, terms.BoletoCeilingEvery) is not { } all) return false;
        // once for each stretch of time: from here on no buyer of the site gets a boleto, and it may be somebody issuing them against others
        if (all == terms.BoletoCeiling) LogReached(logger, all);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "O site chegou ao teto de {Most} boletos neste período: até ele acabar, nenhum outro é emitido.")]
    private static partial void LogReached(ILogger logger, int most);
}
