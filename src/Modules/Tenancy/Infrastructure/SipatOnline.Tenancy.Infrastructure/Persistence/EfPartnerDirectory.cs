using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfPartnerDirectory(PlatformDbContext db) : IPartnerDirectory
{
    public Task<bool> ExistsAsync(TenantId partner, CancellationToken cancellationToken) =>
        db.Tenants.Partners().AnyAsync(tenant => tenant.Id == partner.Value, cancellationToken);

    public Task<bool> TakesCareOfAsync(TenantId partner, TenantId company, CancellationToken cancellationToken) =>
        db.Tenants.Companies().AnyAsync(tenant =>
            tenant.Id == company.Value && tenant.IsActive && tenant.PartnerId == partner.Value &&
            db.Tenants.Any(owner => owner.Id == partner.Value && owner.IsActive), cancellationToken);
}
