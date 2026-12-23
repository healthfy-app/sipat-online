using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Configuration;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The first company, when the settings name one. Without it the platform starts empty, and the operation registers the companies.
/// </summary>
public sealed class FirstCompanySeed(ITenantStore companies, IOptions<TenantRuntimeOptions> settings, TimeProvider clock) : IDatabaseSeed
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var first = settings.Value;
        if (first.Id == Guid.Empty) return;

        if (await companies.FindAsync(new TenantId(first.Id), cancellationToken) is { } stored)
        {
            if (stored.Key.Value != first.Key || stored.Name.Value != first.Name)
                throw new InvalidOperationException("Configured tenant ID does not match the tenant identity stored in the database.");
            return;
        }

        var company = Tenant.Reconstitute(new TenantId(first.Id), first.Key, first.Name, TenantBranding.Default, clock.GetUtcNow(), isActive: true);
        if (!company.IsSuccess) throw new InvalidOperationException($"Configured tenant is invalid: {company.Error.Code}.");
        var added = await companies.AddAsync(company.Value, cancellationToken);
        if (!added.IsSuccess) throw new InvalidOperationException($"Configured tenant could not be added: {added.Error.Code}.");
    }
}
