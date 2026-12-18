using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The addresses of the companies, for a buyer who chooses one: the operation's own and those in use are not to be had. A
/// buyer with a renewal ticket chooses none: the address is the one of the ticket's company.
/// </summary>
public sealed class SiteKeys(ITenantStore tenants, IPortalAddresses addresses, IRenewalTickets renewals)
{
    public async Task<bool> IsTakenAsync(TenantKey key, CancellationToken cancellationToken) =>
        addresses.IsOperation(key.Value) || await tenants.FindByKeyAsync(key, cancellationToken) is not null;

    /// <summary>The company a renewal ticket is of, and what the ticket carries; null when the ticket is not one, its time is over, or the company is not there.</summary>
    public async Task<(Tenant Company, RenewalTicketData Ticket)?> RenewedAsync(string? ticket, CancellationToken cancellationToken) =>
        renewals.Read(ticket) is { } data && await tenants.FindAsync(new TenantId(data.CompanyId), cancellationToken) is { } company ? (company, data) : null;
}
