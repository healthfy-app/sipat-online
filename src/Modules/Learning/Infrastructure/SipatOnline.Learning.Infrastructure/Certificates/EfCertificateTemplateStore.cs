using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>The templates are read through the global company filter: only the company of the request's.</summary>
public sealed class EfCertificateTemplateStore(PlatformDbContext db) : ICertificateTemplateStore
{
    public async Task<StoredCertificateTemplate?> CurrentAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var templateId = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => item.CertificateTemplateId).SingleOrDefaultAsync(cancellationToken);
        return templateId is { } id ? await FindAsync(id, cancellationToken) : null;
    }

    public async Task<StoredCertificateTemplate?> FindAsync(Guid templateId, CancellationToken cancellationToken)
    {
        var row = await db.CertificateTemplates.AsNoTracking().SingleOrDefaultAsync(item => item.Id == templateId, cancellationToken);
        return row is null ? null : new StoredCertificateTemplate(row.Id, CertificateTemplates.From(row));
    }

    public Task<byte[]?> LogoAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId).Select(item => item.CertificateLogoData).SingleOrDefaultAsync(cancellationToken);

    public Task<int?> LogoSizeAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId && item.CertificateLogoData != null)
            .Select(item => (int?)item.CertificateLogoData!.Length).SingleOrDefaultAsync(cancellationToken);

    public async Task<CertificateCompany> CompanyAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => new { item.Name, item.CertificateLogoData, item.CertificateLogoContentType }).SingleAsync(cancellationToken);
        return new CertificateCompany(company.Name,
            company.CertificateLogoData is not null && company.CertificateLogoContentType is not null
                ? new CertificateLogo(company.CertificateLogoData, company.CertificateLogoContentType) : null);
    }

    public async Task<bool> ActiveAsync(Guid companyId, CancellationToken cancellationToken) =>
        await db.Tenants.SingleOrDefaultAsync(item => item.Id == companyId && item.IsActive, cancellationToken) is not null;

    public void Replace(Guid companyId, StoredCertificateTemplate? next, DateTimeOffset createdAt)
    {
        var company = db.Tenants.Local.FirstOrDefault(item => item.Id == companyId)
            ?? throw new InvalidOperationException("The company is changed only after it is found active.");
        if (next is not null)
            db.CertificateTemplates.Add(new CertificateTemplateEntity
            {
                Id = next.Id,
                TenantId = companyId,
                CreatedAt = createdAt,
                CoverData = next.Pictures.Cover?.Data,
                CoverContentType = next.Pictures.Cover?.ContentType,
                EmblemData = next.Pictures.Emblem?.Data,
                EmblemContentType = next.Pictures.Emblem?.ContentType,
                FooterData = next.Pictures.Footer?.Data,
                FooterContentType = next.Pictures.Footer?.ContentType,
            });
        company.CertificateTemplateId = next?.Id;
    }
}
