using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Appearance;
using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfCompanyImages(PlatformDbContext db) : ICompanyImages
{
    private const string Png = "image/png";

    public Task<CompanyImage?> FindLogoAsync(string companyKey, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Key == companyKey && item.IsActive && item.PortalLogoData != null)
            .Select(item => new CompanyImage(item.Id, item.PartnerId, item.PortalLogoData!, Png))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<CompanyImage?> FindBannerAsync(string companyKey, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Key == companyKey && item.IsActive && item.PortalBannerData != null)
            .Select(item => new CompanyImage(item.Id, item.PartnerId, item.PortalBannerData!, item.PortalBannerContentType ?? Png))
            .SingleOrDefaultAsync(cancellationToken);
}
