using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The ceiling in this server's memory: one server charges for the site, and a restart starts the count again. Each stretch
/// of time begins with its first try. An address is only noted once it takes a try, so there are never more of them in
/// memory than the site's own ceiling.
/// </summary>
public sealed class CardCeiling(IOptions<PicPayOptions> options, TimeProvider clock) : ICardCeiling
{
    private readonly Lock door = new();
    private readonly Dictionary<string, int> taken = [];
    private DateTimeOffset since;
    private int all;

    public bool TryTake(string? address)
    {
        var who = address ?? string.Empty;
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
            all++;
            return true;
        }
    }
}
