using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Branding;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanyBrandingQueries(PlatformDbContext db) : ICompanyBrandingQueries
{
    public Task<CompanyBrandingView?> FindAsync(TenantId companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId.Value)
            .Select(item => new CompanyBrandingView(item.Id, item.Key, item.Name, item.LogoReference, item.PrimaryColor, item.SecondaryColor,
                item.CustomDomain, (CompanyPlan)item.Plan, item.Avatar3dDisabled,
                item.PortalBannerData == null ? null : (int?)item.PortalBannerData.Length, item.Kind == TenantKinds.Partner))
            .SingleOrDefaultAsync(cancellationToken);
}
