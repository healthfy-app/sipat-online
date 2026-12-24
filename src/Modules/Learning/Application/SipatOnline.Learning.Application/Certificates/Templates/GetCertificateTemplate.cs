using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates.Pictures;

namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>The pictures the company puts on its certificates, with the logo the operation set for them.</summary>
public sealed class GetCertificateTemplate(CertificateTemplateDoor door, ICertificateTemplateStore store, ICertificateLogoStore logos)
    : IUseCase<CertificateTemplateQuery, CertificateTemplateView>
{
    public async Task<Result<CertificateTemplateView>> HandleAsync(CertificateTemplateQuery query, CancellationToken cancellationToken)
    {
        var company = door.Company();
        if (!company.IsSuccess) return company.Error;
        return Result<CertificateTemplateView>.Success(new CertificateTemplateView(
            await store.CurrentAsync(company.Value, cancellationToken), await logos.SizeAsync(company.Value, cancellationToken)));
    }
}
