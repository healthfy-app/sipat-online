using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The certificates of the test. Notes "issue" in the journal it shares with the audit, to show what came first.</summary>
internal sealed class FakeCertificateStore(List<string> journal) : ICertificateStore
{
    public List<PendingCertificate> Pending { get; } = [];

    /// <summary>The ones already issued that can be opened.</summary>
    public List<KeptCertificate> Kept { get; } = [];

    /// <summary>The ones issued during the test.</summary>
    public List<ParticipationCertificate> Issued { get; } = [];

    /// <summary>The people, besides whoever asked, the last search looked at; null when only their own.</summary>
    public PeopleScope? Others { get; private set; }

    public async Task<Result<ParticipationCertificate>> IssueAsync(
        Guid participantId, Func<CancellationToken, Task<CertificateDecision>> decide, CancellationToken token)
    {
        var decision = await decide(token);
        if (!decision.IsNew) return decision.Answer;
        Issued.Add(decision.Answer.Value);
        journal.Add("issue");
        return decision.Answer;
    }

    public Task<IReadOnlyList<PendingCertificate>> PendingAsync(int limit, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<PendingCertificate>>(Pending);

    public Task<KeptCertificate?> FindAsync(Guid tenantId, Guid participantId, Guid certificateId, PeopleScope? others, CancellationToken token)
    {
        Others = others;
        return Task.FromResult(Kept.Find(kept => kept.Certificate.Id == certificateId));
    }

    public Task<IReadOnlyDictionary<Guid, ParticipationCertificate>> OfAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken token) =>
        Task.FromResult<IReadOnlyDictionary<Guid, ParticipationCertificate>>(
            Kept.Where(kept => ids.Contains(kept.Certificate.Id)).ToDictionary(kept => kept.Certificate.Id, kept => kept.Certificate));
}
