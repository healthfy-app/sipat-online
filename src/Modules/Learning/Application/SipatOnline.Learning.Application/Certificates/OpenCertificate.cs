using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The PDF of a certificate for whoever may read it: the person themselves, and who administrates them.</summary>
public sealed class OpenCertificate(ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach,
    ICertificateStore store, ICertificateDocuments documents) : IUseCase<CertificatePdfQuery, CertificatePdf>
{
    public async Task<Result<CertificatePdf>> HandleAsync(CertificatePdfQuery query, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || !Guid.TryParse(actor.UserId, out var personId))
            return CertificateErrors.NotAllowed;

        // the operation reads a company's certificates from its own pages, with the company in the address
        var reach = await companyReach.CurrentAsync(cancellationToken);
        var others = reach.Level != CompanyLevel.Operation && reach.Manages ? reach.Narrow(PeopleScope.Everyone) : null;
        return await store.FindAsync(tenant.Value, personId, query.CertificateId, others, cancellationToken) is { } certificate
            ? Result<CertificatePdf>.Success(new(certificate.Id, await documents.OpenAsync(certificate, cancellationToken)))
            : CertificateErrors.NotFound;
    }
}
