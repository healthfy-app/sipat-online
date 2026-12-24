using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>The logo of a company's certificates, for the operation to see what it set.</summary>
public sealed class GetCompanyCertificateLogo(CompanyLearningAccess companies, ICertificateLogoStore logos) : IUseCase<CompanyCertificateLogoQuery, byte[]>
{
    public async Task<Result<byte[]>> HandleAsync(CompanyCertificateLogoQuery query, CancellationToken cancellationToken)
    {
        if (await companies.RefuseAsync(query.CompanyId, cancellationToken) is { } refused) return refused;
        return await logos.FindAsync(query.CompanyId, cancellationToken) is { } logo
            ? Result<byte[]>.Success(logo)
            : CertificateLogoErrors.NotSent;
    }
}
