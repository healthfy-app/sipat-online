using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The company's id and the moment the ticket ends, under the server's own keys with a purpose of their own: the ticket of an
/// order, sealed under another, never opens as one of these. It lasts what the settings say (two hours), by the server's clock.
/// </summary>
public sealed class ProtectedRenewalTickets(IDataProtectionProvider protection, IOptions<SiteMailOptions> options, TimeProvider clock) : IRenewalTickets
{
    private const int MaximumLength = 400;

    private readonly IDataProtector protector = protection.CreateProtector("sipat.renewal");

    public string Issue(Guid companyId) =>
        protector.Protect($"{companyId:N}.{(clock.GetUtcNow() + options.Value.RenewalTicketLifetime).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)}");

    public Guid? Read(string? ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket) || ticket.Length > MaximumLength) return null;
        string text;
        try
        {
            text = protector.Unprotect(ticket);
        }
        catch (CryptographicException)
        {
            return null;
        }

        var parts = text.Split('.');
        return parts.Length == 2 && Guid.TryParseExact(parts[0], "N", out var company) &&
            long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ends) &&
            clock.GetUtcNow().ToUnixTimeSeconds() < ends
                ? company
                : null;
    }
}
