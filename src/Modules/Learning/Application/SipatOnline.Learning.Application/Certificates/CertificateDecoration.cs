using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// The pictures of a certificate, chosen only where it is drawn: the ones it was issued with, and its empty places taken by
/// the company's pictures of now, so a banner sent after the certificate was issued appears on it. What the certificate
/// already had stays. Nothing is added when the plan has no personalized certificate.
/// </summary>
public sealed class CertificateDecoration(ICertificateTemplateStore templates, ICompanyPlans plans)
{
    /// <param name="templateId">The template it was issued with; null without one.</param>
    public async Task<DrawnPictures> OfAsync(Guid companyId, Guid? templateId, CancellationToken token)
    {
        var issued = templateId is { } id ? (await templates.FindAsync(companyId, id, token))?.Pictures : null;
        if (issued is { IsFull: true } || !CompanyCapabilities.For(await plans.GetAsync(companyId, token)).CustomCertificate)
            return new DrawnPictures(issued, false);
        var current = (await templates.CurrentAsync(companyId, token))?.Pictures;
        var completed = current is null || issued is null ? current ?? issued : issued.FilledWith(current);
        return new DrawnPictures(completed, completed != issued);
    }
}
