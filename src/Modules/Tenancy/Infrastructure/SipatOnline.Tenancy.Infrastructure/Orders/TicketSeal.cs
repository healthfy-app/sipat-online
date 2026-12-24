using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Closes what a ticket says under the server's own keys, and reads it back. Each kind of ticket has a protector of its own
/// purpose, so one never opens as another. It ends by the server's clock.
/// </summary>
/// <param name="maximumLength">Anything longer is not one of these, and is not even opened.</param>
internal sealed class TicketSeal<TTicket>(IDataProtector protector, int maximumLength, TimeProvider clock) where TTicket : class, IEndingTicket
{
    public long EndAfter(TimeSpan lasts) => (clock.GetUtcNow() + lasts).ToUnixTimeSeconds();

    public string Close(TTicket ticket) => protector.Protect(JsonSerializer.Serialize(ticket));

    /// <summary>What the ticket says; null for one that is over, or that this seal never closed.</summary>
    public TTicket? Open(string? ticket)
    {
        if (string.IsNullOrWhiteSpace(ticket) || ticket.Length > maximumLength) return null;
        try
        {
            var said = JsonSerializer.Deserialize<TTicket>(protector.Unprotect(ticket));
            return said is not null && clock.GetUtcNow().ToUnixTimeSeconds() < said.Ends ? said : null;
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException)
        {
            return null;
        }
    }
}
