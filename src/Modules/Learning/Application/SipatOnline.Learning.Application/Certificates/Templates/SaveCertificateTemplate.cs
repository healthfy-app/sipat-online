using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates.Pictures;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>
/// Saves the pictures of the company's certificates (the personalized certificate, Ouro and above): a cover across the top,
/// an emblem and a picture in the footer. A place nothing is asked of keeps its picture, and the certificates already issued
/// keep the pictures they were issued with.
/// </summary>
public sealed class SaveCertificateTemplate(
    CertificateTemplateDoor door,
    SentPictures pictures,
    ICertificateTemplateStore store,
    ICertificateLogoStore logos,
    AuditedChange change,
    AuditLines lines) : IUseCase<SaveCertificateTemplateCommand, CertificateTemplateView>
{
    public async Task<Result<CertificateTemplateView>> HandleAsync(SaveCertificateTemplateCommand command, CancellationToken cancellationToken)
    {
        var company = await door.ToChangeAsync(cancellationToken);
        if (!company.IsSuccess) return company.Error;
        var asked = pictures.Read(command);
        if (!asked.IsSuccess) return asked.Error;

        StoredCertificateTemplate? template = null;
        var saved = await change.RunAsync(
            async token =>
            {
                // held before it is read: when two people change different places, both changes stay
                if (!await store.HoldAsync(company.Value, token)) return CertificateTemplateErrors.NotFound;
                template = await store.CurrentAsync(company.Value, token);
                var before = template?.Pictures ?? CertificateTemplate.Empty;
                var next = asked.Value.Over(before);
                if (next != before) template = await store.ReplaceAsync(company.Value, next, token);
                return Result<string>.Success(CertificateWords.Changed(before, next));
            },
            told => told.Length == 0 ? [] : [lines.Here("tenant.certificate_template.updated", "tenant", company.Value, told)],
            cancellationToken);
        return saved.IsSuccess
            ? Result<CertificateTemplateView>.Success(new CertificateTemplateView(template, await logos.SizeAsync(company.Value, cancellationToken)))
            : saved.Error;
    }
}
