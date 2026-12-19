using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// A new address on the platform (a partner's, or a company of one) put in place with how it starts: the operation's own
/// addresses and one already in use are refused, and what the address is born with (turned off, its plan, a mark) is
/// written at once. Inside the caller's transaction.
/// </summary>
public sealed class NewAddress(ITenantStore tenants, ICompanySettingsStore companies, IPortalAddresses addresses)
{
    public async Task<Result<Tenant>> OpenAsync(Tenant tenant, Func<CompanySettings, CompanySettings> born, CancellationToken cancellationToken)
    {
        if (addresses.IsOperation(tenant.Key.Value)) return Result<Tenant>.Failure(TenancyErrors.KeyDuplicate);
        var added = await tenants.AddAsync(tenant, cancellationToken);
        if (!added.IsSuccess) return added;
        var settings = await companies.FindAsync(tenant.Id.Value, cancellationToken)
            ?? throw new InvalidOperationException($"The address {tenant.Id.Value:D} was just created and is not there.");
        await companies.SaveAsync(born(settings), cancellationToken);
        return added;
    }
}
