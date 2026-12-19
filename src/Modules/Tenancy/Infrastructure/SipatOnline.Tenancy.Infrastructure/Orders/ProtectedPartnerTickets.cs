using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The partner's id and the moment the ticket ends, under the server's own keys with a purpose of their own: a renewal ticket
/// or an order's, sealed under another, never opens as one of these. It lasts what a renewal ticket lasts, by the server's clock.
/// </summary>
public sealed class ProtectedPartnerTickets(IDataProtectionProvider protection, IOptions<SiteMailOptions> options, TimeProvider clock) : IPartnerTickets
{
    private const int MaximumLength = 1024;

    private readonly IDataProtector protector = protection.CreateProtector("sipat.partner-purchase");

    public string Issue(Guid partnerId) => protector.Protect(JsonSerializer.Serialize(
        new Sealed(partnerId, (clock.GetUtcNow() + options.Value.RenewalTicketLifetime).ToUnixTimeSeconds())));

    public Guid? Read(string? ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket) || ticket.Length > MaximumLength) return null;
        Sealed? text;
        try
        {
            text = JsonSerializer.Deserialize<Sealed>(protector.Unprotect(ticket));
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException)
        {
            return null;
        }

        return text is { PartnerId: var partner, Ends: var ends } && partner != Guid.Empty && clock.GetUtcNow().ToUnixTimeSeconds() < ends ? partner : null;
    }

    private sealed record Sealed(Guid PartnerId, long Ends);
}
