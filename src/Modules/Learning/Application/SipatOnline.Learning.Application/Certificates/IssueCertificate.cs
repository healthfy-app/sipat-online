using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The participant asks for the certificate of a training they concluded; one already issued is given back as it is.</summary>
public sealed class IssueCertificate(LearningActor actor, CertificateCandidates certificates, CertificateIssuing issuing, IAuditTrail audit, TimeProvider clock)
    : IUseCase<IssueCertificateCommand, ParticipationCertificate>
{
    public async Task<Result<ParticipationCertificate>> HandleAsync(IssueCertificateCommand command, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return CertificateErrors.NotAllowed;
        var (participantId, tenant) = participant.Value;
        var candidates = await certificates.ListAsync(tenant.Value, participantId, cancellationToken);
        if (candidates.SingleOrDefault(item => item.Snapshot.SipatEventId == command.SipatEventId) is not { } candidate)
            return CertificateErrors.TrainingNotFound;
        if (candidate.IsIssued) return Result<ParticipationCertificate>.Success(candidate.Snapshot);
        if (!candidate.IsEligible) return CertificateErrors.Pending;

        var issued = await issuing.IssueAsync(new(tenant.Value, participantId, command.SipatEventId, clock.GetUtcNow()), cancellationToken);
        if (!issued.IsSuccess) return issued;
        // it is kept in a transaction of its own: the line is written after it
        await audit.WriteNowAsync(new AuditRecord(participantId.ToString("D"), tenant, "learning.certificate.requested",
            "participation_certificate", issued.Value.Id.ToString("D"), clock.GetUtcNow()), cancellationToken);
        return issued;
    }
}
