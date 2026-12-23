using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>The logo of the certificates is kept with the company.</summary>
public sealed class EfCertificateLogoStore(PlatformDbContext db) : ICertificateLogoStore
{
    public Task<byte[]?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId).Select(item => item.CertificateLogoData).SingleOrDefaultAsync(cancellationToken);

    public Task<int?> SizeAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId && item.CertificateLogoData != null)
            .Select(item => (int?)item.CertificateLogoData!.Length).SingleOrDefaultAsync(cancellationToken);

    public async Task SetAsync(Guid companyId, byte[] png, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.SingleAsync(item => item.Id == companyId, cancellationToken);
        company.CertificateLogoData = png;
        company.CertificateLogoContentType = "image/png";
    }
}
