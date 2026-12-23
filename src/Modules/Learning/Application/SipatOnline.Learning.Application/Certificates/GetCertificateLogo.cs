using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The logo the operation set for the company's certificates, so the preview shows it where the PDF does.</summary>
public sealed class GetCertificateLogo(ICertificateLogoStore logos) : IUseCase<CertificateLogoQuery, byte[]>
{
    public async Task<Result<byte[]>> HandleAsync(CertificateLogoQuery command, CancellationToken cancellationToken) =>
        await logos.FindAsync(command.CompanyId, cancellationToken) is { } data
            ? Result<byte[]>.Success(data)
            : CertificateLogoErrors.NotSent;
}
