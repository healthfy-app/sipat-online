using System.Net;
using System.Net.Sockets;

namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>Who is behind a network address, for a count that is held for each of them.</summary>
public static class AddressOwner
{
    /// <summary>
    /// One connection has a whole network of IPv6 addresses to change between, 2^64 of them: the network is what counts. Any
    /// other address counts as it is written.
    /// </summary>
    public static string Of(string? address) =>
        IPAddress.TryParse(address, out var found) && found is { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false }
            ? Convert.ToHexString(found.GetAddressBytes().AsSpan(0, 8)) : address ?? string.Empty;
}
