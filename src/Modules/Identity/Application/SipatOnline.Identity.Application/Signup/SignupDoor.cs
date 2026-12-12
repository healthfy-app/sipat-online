using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The door of the login page: the way in of who opens the company's address with no access and no key. Every company has
/// it open until it says otherwise, so little comes of it: it only lets ask. Nobody is ever in by it without a person of the
/// company looking, not even who is on the HR list, and how many may ask is held for each address and for the whole line.
/// </summary>
public static class SignupDoor
{
    public const string Name = "Tela de login";

    /// <summary>
    /// How many forms one address may send in a minute. A whole auditorium behind one connection gets through, with the last
    /// ones sending again by themselves. What holds a program is not this, it is the end of the line (<see cref="WaitingLimit"/>):
    /// this keeps it from taking the machine from who is watching the videos.
    /// </summary>
    public const int PerMinute = 300;

    /// <summary>How many may be waiting by the door at the same time: the people the company bought, within what someone can look at.</summary>
    public static int WaitingLimit(int? maxPeople) => Math.Clamp(maxPeople ?? 1_000, 200, 3_000);

    /// <summary>Where the forms an address sends by the door are counted, this minute.</summary>
    public static (string Key, DateTimeOffset Minute) Forms(Guid tenant, string address, DateTime now) =>
        (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"signup-door|{tenant:D}|{Network(address)}"))),
            new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero));

    /// <summary>One connection has a whole network of IPv6 addresses to change between: the network is what counts.</summary>
    private static string Network(string address) =>
        IPAddress.TryParse(address, out var found) && found is { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false }
            ? Convert.ToHexString(found.GetAddressBytes().AsSpan(0, 8)) : address;
}
