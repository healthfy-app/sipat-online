using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The order's id under the server's own keys, which live in the database: a deploy does not break the links already sent.</summary>
public sealed class ProtectedOrderTickets(IDataProtectionProvider protection) : ISiteOrderTickets
{
    private const int MaximumLength = 400;

    private readonly IDataProtector protector = protection.CreateProtector("SipatOnline.SiteOrders.v1");

    public string Issue(Guid orderId) => protector.Protect(orderId.ToString("N"));

    public Guid? Read(string? ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket) || ticket.Length > MaximumLength) return null;
        try
        {
            return Guid.TryParseExact(protector.Unprotect(ticket), "N", out var id) ? id : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
