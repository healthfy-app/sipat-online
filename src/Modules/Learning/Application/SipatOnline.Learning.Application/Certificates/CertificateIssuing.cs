using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// Issues a certificate once, whoever asks for it (the person or the worker) and however many times at once: whether they
/// concluded is decided again here, on facts nobody changes meanwhile, and a certificate already issued is given back as it is.
/// </summary>
public sealed class CertificateIssuing(CertificateCandidates candidates, ICertificateStore store, CertificateArchiveSignal archive)
{
    public async Task<Result<ParticipationCertificate>> IssueAsync(CertificateRequest request, CancellationToken token)
    {
        var id = Guid.NewGuid();
        var issued = await store.IssueAsync(request.ParticipantId, inside => DecideAsync(request, id, inside), token);
        // the PDF goes to the archive now, not at the archive's next round
        if (issued.IsSuccess) archive.Notify();
        return issued;
    }

    private async Task<CertificateDecision> DecideAsync(CertificateRequest request, Guid id, CancellationToken token)
    {
        var current = await candidates.ListAsync(request.TenantId, request.ParticipantId, token);
        return current.SingleOrDefault(item => item.Snapshot.SipatEventId == request.SipatEventId) switch
        {
            { IsIssued: true } candidate => CertificateDecision.Already(candidate.Snapshot),
            { IsEligible: true } candidate => CertificateDecision.Issue(candidate.Snapshot with { Id = id, IssuedAt = request.IssuedAt }),
            _ => CertificateDecision.Refused(CertificateErrors.Changed),
        };
    }
}
