using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The certificates of the participants: what each may have, and the ones already issued.</summary>
public interface ICertificateStore
{
    /// <summary>One line per training of the participant: the certificate as it was issued, or as it would be now.</summary>
    Task<IReadOnlyList<CertificateCandidate>> CandidatesAsync(Guid tenantId, Guid participantId, CancellationToken token);

    /// <summary>Issues it once: whoever concluded is checked again here, and a certificate already issued is given back as it is.</summary>
    Task<Result<ParticipationCertificate>> IssueAsync(ParticipationCertificate certificate, CancellationToken token);

    /// <summary>Who concluded a training and has no certificate of it, in every company, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<PendingCertificate>> PendingAsync(int limit, CancellationToken token);

    /// <param name="others">Besides the person's own, the certificates of these people of the company; null is only their own.</param>
    Task<ParticipationCertificate?> FindAsync(Guid tenantId, Guid participantId, Guid certificateId, PeopleScope? others, CancellationToken token);
}
