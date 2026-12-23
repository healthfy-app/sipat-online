using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The participant's page of certificates: every training of theirs, the latest first.</summary>
public sealed class ListCertificates(LearningActor actor, CertificateCandidates certificates)
    : IUseCase<CertificatesQuery, IReadOnlyList<CertificateEligibility>>
{
    public async Task<Result<IReadOnlyList<CertificateEligibility>>> HandleAsync(CertificatesQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return CertificateErrors.NotAllowed;
        var candidates = await certificates.ListAsync(participant.Value.Tenant.Value, participant.Value.Id, cancellationToken);
        return Result<IReadOnlyList<CertificateEligibility>>.Success(
            candidates.Select(CertificateEligibility.From).OrderByDescending(item => item.StartsAt).ToArray());
    }
}
