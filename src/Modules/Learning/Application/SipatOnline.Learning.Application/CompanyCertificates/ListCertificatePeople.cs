using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>
/// The page "Certificados": one person per line, a page at a time, searched and counted in the database, so a company of
/// thousands sends 100 lines and not every certificate it ever gave.
/// </summary>
public sealed class ListCertificatePeople(LearningActor actor, ICompanyReach companyReach, ICompanyCertificateQueries certificates)
    : IUseCase<CertificatePeopleQuery, CertificatePeople>
{
    public async Task<Result<CertificatePeople>> HandleAsync(CertificatePeopleQuery query, CancellationToken cancellationToken)
    {
        var company = actor.Company();
        if (!company.IsSuccess) return company.Error;
        var reached = query.Filter with { Scope = (await companyReach.CurrentAsync(cancellationToken)).Narrow(query.Filter.Scope) };
        return Result<CertificatePeople>.Success(
            await certificates.PeopleAsync(company.Value.Value, reached, query.Order, Math.Max(0, query.Skip), cancellationToken));
    }
}
