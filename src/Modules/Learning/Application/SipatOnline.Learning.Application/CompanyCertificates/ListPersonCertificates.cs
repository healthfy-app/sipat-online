using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>One person's certificates, opened from their line; who is out of reach is as if they did not exist.</summary>
public sealed class ListPersonCertificates(LearningActor actor, IReachedPeople people, ICompanyCertificateQueries certificates)
    : IUseCase<PersonCertificatesQuery, IReadOnlyList<PersonCertificate>>
{
    public async Task<Result<IReadOnlyList<PersonCertificate>>> HandleAsync(PersonCertificatesQuery query, CancellationToken cancellationToken)
    {
        var company = actor.Company();
        if (!company.IsSuccess) return CertificateErrors.NotAllowed;
        var tenantId = company.Value.Value;
        if (!await people.ReachesAsync(tenantId, query.ParticipantId, cancellationToken)) return LearningErrors.ReportedPersonNotFound;
        return Result<IReadOnlyList<PersonCertificate>>.Success(
            await certificates.OfPersonAsync(tenantId, query.ParticipantId, query.Training, cancellationToken));
    }
}
