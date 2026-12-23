using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>Every certificate the people reached were given.</summary>
public sealed class ListCompanyCertificates(LearningActor actor, ICompanyReach companyReach, ICompanyCertificateQueries certificates)
    : IUseCase<CompanyCertificatesQuery, IReadOnlyList<CompanyCertificate>>
{
    public async Task<Result<IReadOnlyList<CompanyCertificate>>> HandleAsync(CompanyCertificatesQuery query, CancellationToken cancellationToken)
    {
        var company = actor.Company();
        if (!company.IsSuccess) return CertificateErrors.NotAllowed;
        var reached = (await companyReach.CurrentAsync(cancellationToken)).Narrow(query.Scope);
        return Result<IReadOnlyList<CompanyCertificate>>.Success(await certificates.ListAsync(company.Value.Value, reached, cancellationToken));
    }
}
