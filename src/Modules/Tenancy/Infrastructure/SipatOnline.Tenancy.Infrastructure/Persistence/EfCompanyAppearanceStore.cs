using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Appearance;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanyAppearanceStore(PlatformDbContext db) : ICompanyAppearanceStore
{
    public Task<CompanyAppearance?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId && item.IsActive)
            .Select(item => new CompanyAppearance(item.Id, item.Key, item.Name, item.LogoReference, item.CustomDomain, item.Avatar3dDisabled,
                item.PortalBannerData == null ? null : (int?)item.PortalBannerData.Length))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task SaveAsync(CompanyAppearanceChange change, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.SingleAsync(item => item.Id == change.CompanyId, cancellationToken);
        company.LogoReference = change.LogoReference;
        company.PrimaryColor = change.PrimaryColor;
        company.SecondaryColor = change.SecondaryColor;
        if (change.ReplaceLogo) company.PortalLogoData = change.Logo;
        if (change.ReplaceBanner)
        {
            company.PortalBannerData = change.Banner;
            company.PortalBannerContentType = change.BannerContentType;
        }

        // one save for the change and the audit written before it
        await db.SaveChangesAsync(cancellationToken);
    }
}
