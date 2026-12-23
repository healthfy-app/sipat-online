using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Certificates;

public sealed class EfCertificateTemplateStore(PlatformDbContext db) : ICertificateTemplateStore
{
    public async Task<StoredCertificateTemplate?> CurrentAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var templateId = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => item.CertificateTemplateId).SingleOrDefaultAsync(cancellationToken);
        return templateId is { } id ? await FindAsync(companyId, id, cancellationToken) : null;
    }

    public async Task<StoredCertificateTemplate?> FindAsync(Guid companyId, Guid templateId, CancellationToken cancellationToken)
    {
        var row = await db.CertificateTemplates.AsNoTracking().OfCompany(companyId)
            .SingleOrDefaultAsync(item => item.Id == templateId, cancellationToken);
        return row is null ? null : new StoredCertificateTemplate(row.Id, new CertificateTemplate(
            Picture(row.CoverData, row.CoverContentType),
            Picture(row.EmblemData, row.EmblemContentType),
            Picture(row.FooterData, row.FooterContentType)));
    }

    public async Task<CertificateCompany> CompanyAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId)
            .Select(item => new { item.Name, item.CertificateLogoData, item.CertificateLogoContentType }).SingleAsync(cancellationToken);
        return new CertificateCompany(company.Name, Picture(company.CertificateLogoData, company.CertificateLogoContentType));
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

    private static CertificateLogo? Picture(byte[]? data, string? contentType) =>
        data is null || contentType is null ? null : new CertificateLogo(data, contentType);
}
