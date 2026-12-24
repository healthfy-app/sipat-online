using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates.Templates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>One picture of one of the company's templates.</summary>
public sealed class GetCertificatePicture(CertificateTemplateDoor door, ICertificateTemplateStore store) : IUseCase<CertificatePictureQuery, CertificateLogo>
{
    public async Task<Result<CertificateLogo>> HandleAsync(CertificatePictureQuery query, CancellationToken cancellationToken)
    {
        var company = door.Company();
        if (!company.IsSuccess) return company.Error;
        var pictures = (await store.FindAsync(company.Value, query.TemplateId, cancellationToken))?.Pictures;
        var picture = query.Slot switch
        {
            "cover" => pictures?.Cover,
            "emblem" => pictures?.Emblem,
            "footer" => pictures?.Footer,
            _ => null
        };
        return picture is null ? CertificateTemplateErrors.NotFound : Result<CertificateLogo>.Success(picture);
    }
}
