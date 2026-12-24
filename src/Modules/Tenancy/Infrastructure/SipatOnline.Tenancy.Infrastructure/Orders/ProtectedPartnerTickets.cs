using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Infrastructure.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The partner's id and the moment the ticket ends, under the server's own keys with a purpose of their own: a renewal ticket
/// or an order's, sealed under another, never opens as one of these. It lasts what a renewal ticket lasts, by the server's clock.
/// </summary>
public sealed class ProtectedPartnerTickets(IDataProtectionProvider protection, IOptions<SiteMailOptions> options, TimeProvider clock) : IPartnerTickets
{
    private const int MaximumLength = 1024;

    private readonly TicketSeal<Sealed> seal = new(protection.CreateProtector("sipat.partner-purchase"), MaximumLength, clock);

    public string Issue(Guid partnerId) => seal.Close(new Sealed(partnerId, seal.EndAfter(options.Value.RenewalTicketLifetime)));

    public Guid? Read(string? ticket) => seal.Open(ticket) is { PartnerId: var partner } && partner != Guid.Empty ? partner : null;

    private sealed record Sealed(Guid PartnerId, long Ends) : IEndingTicket;
}
