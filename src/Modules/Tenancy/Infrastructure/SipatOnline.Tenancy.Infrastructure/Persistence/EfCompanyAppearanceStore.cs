using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Appearance;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanyAppearanceStore(PlatformDbContext db) : ICompanyAppearanceStore
{
    public Task<CompanyAppearance?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId && item.IsActive)
            .Select(item => new CompanyAppearance(item.Id, item.Key, item.Name, item.LogoReference, item.Avatar3dDisabled,
                item.PortalBannerVersion))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task SaveAsync(CompanyAppearanceChange change, CancellationToken cancellationToken)
    {
        var id = change.CompanyId;
        // one update, sent on its own: the row holds the company's pictures, and none is read to change a color
        var kept = await db.Tenants.Where(item => item.Id == id).ExecuteUpdateAsync(set =>
        {
            set.SetProperty(item => item.LogoReference, change.LogoReference)
                .SetProperty(item => item.PrimaryColor, change.PrimaryColor)
                .SetProperty(item => item.SecondaryColor, change.SecondaryColor);
            if (change.ReplaceLogo) set.SetProperty(item => item.PortalLogoData, change.Logo);
            if (change.ReplaceBanner)
            {
                set.SetProperty(item => item.PortalBannerData, change.Banner)
                    .SetProperty(item => item.PortalBannerContentType, change.BannerContentType);
            }
        }, cancellationToken);
        if (kept == 0) throw new InvalidOperationException($"The company {id:D} was read and is not there any more.");
    }
}
