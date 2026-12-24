using System.Net;
using System.Net.Sockets;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// How many times something may be done in each stretch of time, by the whole site and at the request of one address, kept in
/// this server's memory: one server charges for the site, and a restart starts the count again. Each stretch begins with its
/// first try. An address is only noted once it takes a try, so there are never more of them in memory than the site's own
/// ceiling.
/// </summary>
internal sealed class SiteCeiling(TimeProvider clock)
{
    private readonly Lock door = new();
    private readonly Dictionary<string, int> taken = [];
    private DateTimeOffset since;
    private int all;

    /// <summary>How many the site took in this stretch, with this one; null when the address, or the site, has none left.</summary>
    public int? Take(string? address, int most, int each, TimeSpan every)
    {
        var who = Who(address);
        lock (door)
        {
            var now = clock.GetUtcNow();
            if (now - since >= every)
            {
                (since, all) = (now, 0);
                taken.Clear();
            }

            var mine = taken.GetValueOrDefault(who);
            if (all >= most || mine >= each) return null;
            taken[who] = mine + 1;
            return ++all;
        }
    }

    /// <summary>How many were taken in the stretch of the last try.</summary>
    public int Taken
    {
        get { lock (door) return all; }
    }

    /// <summary>
    /// Gives back one taken for the address, when what it was taken for was refused. Taken in a stretch that has ended, it
    /// frees one of the new stretch instead: one more try, never one less.
    /// </summary>
    public void GiveBack(string? address)
    {
        var who = Who(address);
        lock (door)
        {
            if (all > 0) all--;
            if (taken.GetValueOrDefault(who) is > 0 and var mine) taken[who] = mine - 1;
        }
    }

    /// <summary>Whoever has an IPv6 address has the 2^64 of its network: they count as one.</summary>
    private static string Who(string? address) =>
        IPAddress.TryParse(address, out var ip) && ip is { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false }
            ? Convert.ToHexString(ip.GetAddressBytes().AsSpan(0, 8))
            : address ?? string.Empty;
}
