using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfPlatformUserManagementStore(PlatformDbContext dbContext) :
    IPlatformUserManagementStore
{
    public Task<PlatformTenantReference?> FindAsync(
        Guid tenantId,
        CancellationToken cancellationToken) =>
        dbContext.Tenants.Companies()
            .AsNoTracking()
            .Where(tenant => tenant.Id == tenantId)
            .Select(tenant => new PlatformTenantReference(
                tenant.Id,
                tenant.Key,
                tenant.Name,
                tenant.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
}
