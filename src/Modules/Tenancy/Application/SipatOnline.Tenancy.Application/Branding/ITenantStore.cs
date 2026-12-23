using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Branding;

public interface ITenantStore
{
    Task<Tenant?> FindAsync(TenantId tenantId, CancellationToken cancellationToken);

    Task<Tenant?> FindByKeyAsync(TenantKey tenantKey, CancellationToken cancellationToken);

    Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken);

    Task<Result<Tenant>> AddAsync(Tenant tenant, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps which partner takes care of the company, or that none does, and nothing else of it: what another person changed
    /// in the meantime stays. A company marked as a demonstration put under a partner that already has one is refused with
    /// <see cref="Partners.PartnerErrors.DemoExists"/>, and one that is no longer there, with
    /// <see cref="Partners.PartnerErrors.CompanyNotFound"/>.
    /// </summary>
    Task<Result<Done>> SavePartnerAsync(Tenant company, CancellationToken cancellationToken);
}
