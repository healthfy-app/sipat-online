using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>Whether the operation already set the logo of a company's certificates.</summary>
public sealed class GetCertificateLogoStatus(CompanyLearningAccess companies, ICertificateLogoStore logos)
    : IUseCase<CertificateLogoStatusQuery, CertificateLogoStatus>
{
    public async Task<Result<CertificateLogoStatus>> HandleAsync(CertificateLogoStatusQuery query, CancellationToken cancellationToken)
    {
        if (await companies.RefuseAsync(query.CompanyId, cancellationToken) is { } refused) return refused;
        return Result<CertificateLogoStatus>.Success(new(await logos.SizeAsync(query.CompanyId, cancellationToken) is not null));
    }
}
