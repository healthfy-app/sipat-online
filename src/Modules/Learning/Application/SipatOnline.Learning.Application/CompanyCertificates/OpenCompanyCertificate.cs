using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>The PDF of any certificate of a company, for the operation.</summary>
public sealed class OpenCompanyCertificate(CompanyLearningAccess companies, ICertificateStore store, ICertificateDocuments documents)
    : IUseCase<CompanyCertificatePdfQuery, CertificatePdf>
{
    public async Task<Result<CertificatePdf>> HandleAsync(CompanyCertificatePdfQuery query, CancellationToken cancellationToken)
    {
        if (await companies.RefuseAsync(query.CompanyId, cancellationToken) is { } refused) return refused;
        return await store.FindAsync(query.CompanyId, Guid.Empty, query.CertificateId, PeopleScope.Everyone, cancellationToken) is { } certificate
            ? Result<CertificatePdf>.Success(new(certificate.Id, await documents.OpenAsync(certificate, cancellationToken)))
            : CertificateErrors.NotFound;
    }
}
