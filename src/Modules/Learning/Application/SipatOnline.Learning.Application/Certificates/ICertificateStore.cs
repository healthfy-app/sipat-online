using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The certificates already issued, one per person and training.</summary>
public interface ICertificateStore
{
    /// <summary>
    /// Keeps the certificate <paramref name="decide"/> says to issue. It decides inside a transaction whose facts nobody
    /// changes, and again when another one got in the way; when it never gets through, <see cref="CertificateErrors.Busy"/>.
    /// Two at the same moment keep one: both are given back the one that got there first.
    /// </summary>
    Task<Result<ParticipationCertificate>> IssueAsync(
        Guid participantId, Func<CancellationToken, Task<CertificateDecision>> decide, CancellationToken token);

    /// <summary>Who concluded a training and has no certificate of it, in every company, at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<PendingCertificate>> PendingAsync(int limit, CancellationToken token);

    /// <param name="others">Besides the person's own, the certificates of these people of the company; null is only their own.</param>
    Task<KeptCertificate?> FindAsync(Guid tenantId, Guid participantId, Guid certificateId, PeopleScope? others, CancellationToken token);

    /// <summary>These certificates of the company; one that does not exist any more is left out.</summary>
    Task<IReadOnlyDictionary<Guid, ParticipationCertificate>> OfAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken token);
}
