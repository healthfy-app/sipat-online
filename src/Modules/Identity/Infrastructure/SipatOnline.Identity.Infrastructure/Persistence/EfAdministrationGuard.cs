using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfAdministrationGuard(PlatformDbContext db) : IAdministrationGuard
{
    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) =>
        CompanyLevels.LockCompanyAsync(db, tenantId.Value, cancellationToken);

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
        CompanyLevels.OthersAdministerAsync(db, tenantId.Value, leaving, cancellationToken);
}
