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
    /// <summary>The address alone, born as the platform makes every company: refused when it is the operation's or already in use.</summary>
    public Task<Result<Tenant>> OpenAsync(Tenant tenant, CancellationToken cancellationToken) =>
        addresses.IsOperation(tenant.Key.Value)
            ? Task.FromResult(Result<Tenant>.Failure(TenancyErrors.KeyDuplicate))
            : tenants.AddAsync(tenant, cancellationToken);

    public async Task<Result<Tenant>> OpenAsync(Tenant tenant, Func<CompanySettings, CompanySettings> born, CancellationToken cancellationToken)
    {
        var added = await OpenAsync(tenant, cancellationToken);
        if (!added.IsSuccess) return added;
        var settings = await companies.FindAsync(tenant.Id.Value, cancellationToken)
            ?? throw new InvalidOperationException($"The address {tenant.Id.Value:D} was just created and is not there.");
        var saved = await companies.SaveBornAsync(born(settings), cancellationToken);
        return saved.IsSuccess ? added : Result<Tenant>.Failure(saved.Error);
    }
}
