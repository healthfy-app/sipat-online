using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The door of the login page: the way in of who opens the company's address with no access and no key. Every company has
/// it open until it says otherwise, so little comes of it: it only lets ask. Nobody is ever in by it without a person of the
/// company looking, not even who is on the HR list, and how many may ask is held for each address and for the whole line.
/// </summary>
public static class SignupDoor
{
    public const string Name = "Tela de login";

    private const int FewestWaiting = 200;
    private const int MostWaiting = 3_000;
    private const int WaitingOfUnlimited = 1_000;

    /// <summary>How many may be waiting by the door at the same time: the people the company bought, within what someone can look at.</summary>
    public static int WaitingLimit(int? maxPeople) => Math.Clamp(maxPeople ?? WaitingOfUnlimited, FewestWaiting, MostWaiting);

    /// <summary>Where the forms an address sends by the door are counted, this minute.</summary>
    public static (string Key, DateTimeOffset Minute) Forms(TenantId tenant, string address, DateTime now) =>
        (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"signup-door|{tenant.Value:D}|{Network(address)}"))),
            new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero));

    /// <summary>One connection has a whole network of IPv6 addresses to change between: the network is what counts.</summary>
    private static string Network(string address) =>
        IPAddress.TryParse(address, out var found) && found is { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false }
            ? Convert.ToHexString(found.GetAddressBytes().AsSpan(0, 8)) : address;
}
