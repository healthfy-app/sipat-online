using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Provisioning;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Opens the company of an order as it was sold: its address, its administrator, its plan and its limit of people. One that
/// still waits to be let in is made whole and left turned off, as one the operation turned off: its address answers nobody.
/// </summary>
public sealed class SiteCompanyOpener(ITenantStore tenants, IInitialClientAdminProvisioner administrators, ICompanySettingsStore companies,
    IAuditTrail audit, IPortalAddresses addresses, TimeProvider clock)
{
    /// <summary>Who the company's history says opened it: nobody of the operation did.</summary>
    private const string Actor = AuditActors.Site;

    public async Task<Result<Tenant>> OpenAsync(SiteOrder order, string? password, CancellationToken cancellationToken)
    {
        var created = Tenant.Create(order.Buyer.Key, order.Buyer.Company, clock.GetUtcNow());
        if (!created.IsSuccess) return created;
        var tenant = created.Value;
        // the address chosen with the password is as free as the one chosen with the order: never the operation's
        if (addresses.IsOperation(tenant.Key.Value)) return Result<Tenant>.Failure(SiteOrderErrors.KeyTaken);

        // bought from a partner's panel: the company is born the partner's, while the partner is still there
        if (order.PartnerId is { } partnerId && await tenants.FindAsync(new TenantId(partnerId), cancellationToken) is { Kind: TenantKind.Partner } partner)
            tenant.LinkToPartner(partner);

        var added = await tenants.AddAsync(tenant, cancellationToken);
        if (!added.IsSuccess) return Result<Tenant>.Failure(SiteOrderErrors.KeyTaken);

        var administrator = await administrators.ProvisionAsync(tenant.Id, order.Buyer.Email, order.Buyer.Name, password, cancellationToken);
        if (!administrator.IsSuccess) return Result<Tenant>.Failure(administrator.Error);

        await audit.WriteAsync(new AuditRecord(Actor, tenant.Id, "tenant.bought", "tenant", tenant.Id.Value.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
        var settings = await companies.FindAsync(tenant.Id.Value, cancellationToken)
            ?? throw new InvalidOperationException($"The company {tenant.Id.Value:D} was just created and is not there.");
        var opened = settings with { Plan = order.Plan, MaxPeople = order.People, IsActive = order.IsLetIn };
        // the thirty days count from the day the company opens: one that still waits at the door has no date yet
        if (order.IsLetIn)
        {
            var until = CompanyAccess.FirstUntil(Brasilia.Today(clock));
            await audit.WriteAsync(new AuditRecord(Actor, tenant.Id, "tenant.access_until", "tenant", tenant.Id.Value.ToString("D"), clock.GetUtcNow(),
                AccessDetail.Of(settings.AccessUntil, until) + " · compra"), cancellationToken);
            opened = opened with { AccessUntil = until };
        }

        await companies.SaveAsync(opened, cancellationToken);
        return created;
    }
}
