using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>The PDF of any certificate of a company, for the operation.</summary>
public sealed class OpenCompanyCertificate(CompanyLearningAccess companies, ICertificateStore store, CertificateOpening opening)
    : IUseCase<CompanyCertificatePdfQuery, CertificatePdf>
{
    public async Task<Result<CertificatePdf>> HandleAsync(CompanyCertificatePdfQuery query, CancellationToken cancellationToken)
    {
        if (await companies.RefuseAsync(query.CompanyId, cancellationToken) is { } refused) return refused;
        return await store.FindAsync(query.CompanyId, Guid.Empty, query.CertificateId, PeopleScope.Everyone, cancellationToken) is { } kept
            ? Result<CertificatePdf>.Success(new(kept.Certificate.Id, await opening.OpenAsync(kept, cancellationToken)))
            : CertificateErrors.NotFound;
    }
}
