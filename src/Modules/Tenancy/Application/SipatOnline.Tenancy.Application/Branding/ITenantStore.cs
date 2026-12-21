using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Branding;

public interface ITenantStore
{
    Task<Tenant?> FindAsync(TenantId tenantId, CancellationToken cancellationToken);

    Task<Tenant?> FindByKeyAsync(TenantKey tenantKey, CancellationToken cancellationToken);

    Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken);

    Task<Result<Tenant>> AddAsync(Tenant tenant, CancellationToken cancellationToken);

    Task SaveAsync(Tenant tenant, CancellationToken cancellationToken);

    /// <summary>
    /// <see cref="SaveAsync"/> for a change the database may refuse: a company marked as a demonstration put under a partner
    /// that already has one is refused with <see cref="Partners.PartnerErrors.DemoExists"/>.
    /// </summary>
    async Task<Result<bool>> TrySaveAsync(Tenant tenant, CancellationToken cancellationToken)
    {
        await SaveAsync(tenant, cancellationToken);
        return Result<bool>.Success(true);
    }
}
