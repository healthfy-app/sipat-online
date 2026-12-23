using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>One picture of one of the company's templates.</summary>
public sealed class GetCertificatePicture(ICertificateTemplateStore store) : IUseCase<CertificatePictureQuery, CertificateLogo>
{
    public async Task<Result<CertificateLogo>> HandleAsync(CertificatePictureQuery query, CancellationToken cancellationToken)
    {
        var pictures = (await store.FindAsync(query.CompanyId, query.TemplateId, cancellationToken))?.Pictures;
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
