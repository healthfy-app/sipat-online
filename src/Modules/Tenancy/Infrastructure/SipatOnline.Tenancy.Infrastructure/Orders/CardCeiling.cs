using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The ceiling in this server's memory: one server charges for the site, and a restart starts the count again. Each stretch
/// of time begins with its first try. An address is only noted once it takes a try, so there are never more of them in
/// memory than the site's own ceiling.
/// </summary>
public sealed partial class CardCeiling(IOptions<PicPayOptions> options, TimeProvider clock, ILogger<CardCeiling> logger) : ICardCeiling
{
    private readonly Lock door = new();
    private readonly Dictionary<string, int> taken = [];
    private DateTimeOffset since;
    private int all;

    public bool TryTake(string? address)
    {
        var who = Who(address);
        lock (door)
        {
            var now = clock.GetUtcNow();
            if (now - since >= options.Value.CardCeilingEvery)
            {
                (since, all) = (now, 0);
                taken.Clear();
            }

            var mine = taken.GetValueOrDefault(who);
            if (all >= options.Value.CardCeiling || mine >= options.Value.CardCeilingEach) return false;
            taken[who] = mine + 1;
            // once for each stretch of time: from here on no buyer of the site pays by card, and it may be somebody testing cards
            if (++all == options.Value.CardCeiling) LogReached(logger, all);
            return true;
        }
    }

    /// <summary>Whoever has an IPv6 address has the 2^64 of its network: they count as one.</summary>
    private static string Who(string? address) =>
        IPAddress.TryParse(address, out var ip) && ip is { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false }
            ? Convert.ToHexString(ip.GetAddressBytes().AsSpan(0, 8))
            : address ?? string.Empty;

    [LoggerMessage(Level = LogLevel.Warning, Message = "O site chegou ao teto de {Most} cartões neste período: até ele acabar, só o Pix é aceito.")]
    private static partial void LogReached(ILogger logger, int most);
}
