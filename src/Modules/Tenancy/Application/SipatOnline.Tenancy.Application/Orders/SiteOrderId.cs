using System.Security.Cryptography;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The id of an order, taken from the id the browser gave to its request: the same request, sent twice, is the same order. It
/// is a digest, since the order's id is seen by others (the gateway, the operation) and the request's must not be.
/// </summary>
internal static class SiteOrderId
{
    private const int Bytes = 16;

    public static Guid Of(Guid? request) =>
        request is { } id && id != Guid.Empty ? new Guid(SHA256.HashData(id.ToByteArray()).AsSpan(0, Bytes)) : Guid.CreateVersion7();
}
