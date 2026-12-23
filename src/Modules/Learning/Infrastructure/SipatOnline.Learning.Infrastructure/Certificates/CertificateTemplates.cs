using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The pictures of a certificate, read only where it is drawn: the ones it was issued with, and its empty places taken by the
/// company's pictures of now, so a banner sent after the certificate was issued appears on it. What the certificate already
/// had stays. Nothing is added when the plan has no personalized certificate.
/// </summary>
public sealed class CertificateTemplates(PlatformDbContext db)
{
    /// <param name="templateId">The template it was issued with; null without one.</param>
    public async Task<DrawnPictures> OfAsync(Guid tenantId, Guid? templateId, CancellationToken token)
    {
        var issued = await FindAsync(tenantId, templateId, token);
        var completed = await CompleteAsync(tenantId, issued, token);
        return new DrawnPictures(completed, completed != issued);
    }

    public static CertificateTemplate From(CertificateTemplateEntity row) => new(
        Picture(row.CoverData, row.CoverContentType),
        Picture(row.EmblemData, row.EmblemContentType),
        Picture(row.FooterData, row.FooterContentType));

    private async Task<CertificateTemplate?> FindAsync(Guid tenantId, Guid? templateId, CancellationToken token)
    {
        if (templateId is not { } id) return null;
        var row = await db.CertificateTemplates.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id && item.TenantId == tenantId, token);
        return row is null ? null : From(row);
    }

    private async Task<CertificateTemplate?> CompleteAsync(Guid tenantId, CertificateTemplate? issued, CancellationToken token)
    {
        if (issued is { IsFull: true }) return issued;
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId)
            .Select(item => new { item.Plan, item.CertificateTemplateId }).SingleAsync(token);
        if (!CompanyCapabilities.Of(company.Plan).CustomCertificate) return issued;
        var current = await FindAsync(tenantId, company.CertificateTemplateId, token);
        return current is null || issued is null ? current ?? issued : issued.FilledWith(current);
    }

    private static CertificateLogo? Picture(byte[]? data, string? contentType) =>
        data is null || contentType is null ? null : new CertificateLogo(data, contentType);
}
