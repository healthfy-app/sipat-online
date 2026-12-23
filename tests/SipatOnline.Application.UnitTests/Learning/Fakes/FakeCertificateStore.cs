using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The certificates of the test. Notes "issue" in the journal it shares with the audit, to show what came first.</summary>
internal sealed class FakeCertificateStore(List<string> journal) : ICertificateStore
{
    public List<CertificateCandidate> Candidates { get; } = [];

    public List<PendingCertificate> Pending { get; } = [];

    public ParticipationCertificate? Kept { get; init; }

    /// <summary>Whose certificate is not issued any more: they did not conclude it after all.</summary>
    public HashSet<Guid> Refuses { get; } = [];

    public List<ParticipationCertificate> Issued { get; } = [];

    /// <summary>The people, besides whoever asked, the last search looked at; null when only their own.</summary>
    public PeopleScope? Others { get; private set; }

    public Task<IReadOnlyList<CertificateCandidate>> CandidatesAsync(Guid tenantId, Guid participantId, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<CertificateCandidate>>(Candidates);

    public Task<Result<ParticipationCertificate>> IssueAsync(ParticipationCertificate certificate, CancellationToken token)
    {
        if (Refuses.Contains(certificate.ParticipantId)) return Task.FromResult(Result<ParticipationCertificate>.Failure(CertificateErrors.Changed));
        Issued.Add(certificate);
        journal.Add("issue");
        return Task.FromResult(Result<ParticipationCertificate>.Success(certificate));
    }

    public Task<IReadOnlyList<PendingCertificate>> PendingAsync(int limit, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<PendingCertificate>>(Pending);

    public Task<ParticipationCertificate?> FindAsync(Guid tenantId, Guid participantId, Guid certificateId, PeopleScope? others, CancellationToken token)
    {
        Others = others;
        return Task.FromResult(Kept is { } kept && kept.Id == certificateId ? kept : null);
    }
}
