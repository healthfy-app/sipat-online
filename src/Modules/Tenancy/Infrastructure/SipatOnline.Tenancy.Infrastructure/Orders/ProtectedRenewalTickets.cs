using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The company's id, who asked and the moment the ticket ends, under the server's own keys with a purpose of their own: the
/// ticket of an order, sealed under another, never opens as one of these. It lasts what the settings say (two hours), by the
/// server's clock.
/// </summary>
public sealed class ProtectedRenewalTickets(IDataProtectionProvider protection, IOptions<SiteMailOptions> options, TimeProvider clock) : IRenewalTickets
{
    /// <summary>Room for a long name and e-mail once sealed; anything longer is not one of these.</summary>
    private const int MaximumLength = 2048;

    private readonly IDataProtector protector = protection.CreateProtector("sipat.renewal");

    public string Issue(RenewalTicketData data) => protector.Protect(JsonSerializer.Serialize(
        new Sealed(data.CompanyId, data.Name, data.Email, (clock.GetUtcNow() + options.Value.RenewalTicketLifetime).ToUnixTimeSeconds())));

    public RenewalTicketData? Read(string? ticket)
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

        return text is { CompanyId: var company, Ends: var ends } && company != Guid.Empty && clock.GetUtcNow().ToUnixTimeSeconds() < ends
            ? new RenewalTicketData(company, text.Name, text.Email)
            : null;
    }

    private sealed record Sealed(Guid CompanyId, string? Name, string? Email, long Ends);
}
