using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders.Renewals;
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

    private readonly TicketSeal<Sealed> seal = new(protection.CreateProtector("sipat.renewal"), MaximumLength, clock);

    public string Issue(RenewalTicketData data) =>
        seal.Close(new Sealed(data.CompanyId, data.Name, data.Email, seal.EndAfter(options.Value.RenewalTicketLifetime)));

    public RenewalTicketData? Read(string? ticket) => seal.Open(ticket) is { CompanyId: var company } said && company != Guid.Empty
        ? new RenewalTicketData(company, said.Name, said.Email)
        : null;

    private sealed record Sealed(Guid CompanyId, string? Name, string? Email, long Ends) : IEndingTicket;
}
