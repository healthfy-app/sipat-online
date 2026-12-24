using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates.Templates;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>The logo the operation set for the company's certificates, so the preview shows it where the PDF does.</summary>
public sealed class GetCertificateLogo(CertificateTemplateDoor door, ICertificateLogoStore logos) : IUseCase<CertificateLogoQuery, byte[]>
{
    public async Task<Result<byte[]>> HandleAsync(CertificateLogoQuery query, CancellationToken cancellationToken)
    {
        var company = door.Company();
        if (!company.IsSuccess) return company.Error;
        return await logos.FindAsync(company.Value, cancellationToken) is { } data
            ? Result<byte[]>.Success(data)
            : CertificateLogoErrors.NotSent;
    }
}
