using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>One picture of one of the company's templates.</summary>
public sealed class GetCertificatePicture(ICertificateTemplateStore store) : IUseCase<CertificatePictureQuery, CertificateLogo>
{
    public async Task<Result<CertificateLogo>> HandleAsync(CertificatePictureQuery command, CancellationToken cancellationToken)
    {
        var pictures = (await store.FindAsync(command.TemplateId, cancellationToken))?.Pictures;
        var picture = command.Slot switch
        {
            "cover" => pictures?.Cover,
            "emblem" => pictures?.Emblem,
            "footer" => pictures?.Footer,
            _ => null
        };
        return picture is null ? Result<CertificateLogo>.Failure(CertificateTemplateErrors.NotFound) : Result<CertificateLogo>.Success(picture);
    }
}
