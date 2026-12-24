using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Templates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

public sealed class EfCertificateTemplateStore(PlatformDbContext db, TimeProvider clock) : ICertificateTemplateStore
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

    /// <summary>The gentle lock of the company's row: whoever only refers to the company, as everything it does, does not wait.</summary>
    public async Task<bool> HoldAsync(Guid companyId, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<Guid>(
            $"""SELECT "Id" AS "Value" FROM tenancy."Tenants" WHERE "Id" = {companyId} AND "IsActive" FOR NO KEY UPDATE""")
            .ToListAsync(cancellationToken)).Count > 0;

    public async Task<StoredCertificateTemplate?> ReplaceAsync(Guid companyId, CertificateTemplate next, CancellationToken cancellationToken)
    {
        var made = next == CertificateTemplate.Empty ? null : new StoredCertificateTemplate(Guid.CreateVersion7(), next);
        if (made is not null)
        {
            db.CertificateTemplates.Add(new CertificateTemplateEntity
            {
                Id = made.Id,
                TenantId = companyId,
                CreatedAt = clock.GetUtcNow(),
                CoverData = next.Cover?.Data,
                CoverContentType = next.Cover?.ContentType,
                EmblemData = next.Emblem?.Data,
                EmblemContentType = next.Emblem?.ContentType,
                FooterData = next.Footer?.Data,
                FooterContentType = next.Footer?.ContentType,
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        Guid? id = made?.Id;
        await db.Tenants.Where(item => item.Id == companyId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.CertificateTemplateId, id), cancellationToken);
        return made;
    }

    private static CertificateLogo? Picture(byte[]? data, string? contentType) =>
        data is null || contentType is null ? null : new CertificateLogo(data, contentType);
}
