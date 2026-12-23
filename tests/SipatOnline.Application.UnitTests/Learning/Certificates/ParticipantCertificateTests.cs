using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

public sealed class ParticipantCertificateTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Participant = Guid.NewGuid();
    private readonly List<string> journal = [];

    [Fact]
    public async Task A_concluded_training_gives_its_certificate_and_the_audit_line_after_it()
    {
        var training = Guid.NewGuid();
        var store = new FakeCertificateStore(journal) { Candidates = { Candidate(training, concluded: true) } };
        var audit = new FakeAuditTrail(journal);

        var issued = await Issue(store, audit).HandleAsync(new(training), CancellationToken.None);

        Assert.Equal((training, Now), (issued.Value.SipatEventId, issued.Value.IssuedAt));
        Assert.NotEqual(Guid.Empty, issued.Value.Id);
        Assert.Equal(["issue", "audit:learning.certificate.requested"], journal);
        Assert.Equal(issued.Value.Id.ToString("D"), Assert.Single(audit.Records).SubjectId);
    }

    [Fact]
    public async Task A_certificate_already_issued_is_given_back_as_it_is()
    {
        var training = Guid.NewGuid();
        var candidate = Candidate(training, concluded: true, issuedAt: Now.AddDays(-3));
        var store = new FakeCertificateStore(journal) { Candidates = { candidate } };

        Assert.Same(candidate.Snapshot, (await Issue(store).HandleAsync(new(training), CancellationToken.None)).Value);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task Refuses_what_was_not_concluded_and_what_is_not_theirs()
    {
        var training = Guid.NewGuid();
        var store = new FakeCertificateStore(journal) { Candidates = { Candidate(training, concluded: false) } };

        Assert.Equal(CertificateErrors.Pending, (await Issue(store).HandleAsync(new(training), CancellationToken.None)).Error);
        Assert.Equal(CertificateErrors.TrainingNotFound, (await Issue(store).HandleAsync(new(Guid.NewGuid()), CancellationToken.None)).Error);
        Assert.Equal(CertificateErrors.NotAllowed, (await Issue(store, actor: FakeCurrentActor.Administrator).HandleAsync(new(training), CancellationToken.None)).Error);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task The_page_lists_the_latest_training_first_and_the_certificate_only_once_issued()
    {
        var (older, latest) = (Guid.NewGuid(), Guid.NewGuid());
        var store = new FakeCertificateStore(journal)
        {
            Candidates = { Candidate(older, concluded: true, issuedAt: Now, startsAt: Now.AddYears(-1)), Candidate(latest, concluded: true, startsAt: Now) }
        };

        var page = (await new ListCertificates(Actor(), store).HandleAsync(new(), CancellationToken.None)).Value;

        Assert.Equal([(latest, false), (older, true)], page.Select(item => (item.SipatEventId, item.Certificate is not null)));
    }

    [Fact]
    public async Task Who_administrates_opens_the_certificates_of_the_people_they_reach_and_no_others()
    {
        var unit = Guid.NewGuid();
        var kept = Candidate(Guid.NewGuid(), concluded: true, issuedAt: Now).Snapshot;
        var store = new FakeCertificateStore(journal) { Kept = kept };

        var opened = await Open(store, CompanyReach.Coordinator([unit])).HandleAsync(new(kept.Id), CancellationToken.None);
        Assert.Equal($"certificado-sipat-{kept.Id:N}.pdf", opened.Value.FileName);
        Assert.Equal([unit], store.Others!.Units);

        await Open(store, CompanyReach.Administrator).HandleAsync(new(kept.Id), CancellationToken.None);
        Assert.True(store.Others!.IsEveryone);

        // a collaborator, and the operation outside its own pages, only their own
        await Open(store, CompanyReach.Collaborator).HandleAsync(new(kept.Id), CancellationToken.None);
        Assert.Null(store.Others);
        await Open(store, CompanyReach.Operation).HandleAsync(new(kept.Id), CancellationToken.None);
        Assert.Null(store.Others);

        Assert.Equal(CertificateErrors.NotFound, (await Open(store, CompanyReach.Administrator).HandleAsync(new(Guid.NewGuid()), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task The_round_of_the_worker_counts_only_what_it_issued()
    {
        var (concluded, gone) = (Guid.NewGuid(), Guid.NewGuid());
        var store = new FakeCertificateStore(journal)
        {
            Pending = { new(Company, concluded, Guid.NewGuid(), Now.AddDays(-1)), new(Company, gone, Guid.NewGuid(), Now) },
            Refuses = { gone }
        };

        Assert.Equal(1, await new CertificateAutoIssuer(store).IssuePendingAsync(CancellationToken.None));
        // the date on it is the day the last video was finished
        Assert.Equal((concluded, Now.AddDays(-1)), (store.Issued.Single().ParticipantId, store.Issued.Single().IssuedAt));
    }

    private IssueCertificate Issue(FakeCertificateStore store, FakeAuditTrail? audit = null, FakeCurrentActor? actor = null) =>
        new(Actor(actor), store, audit ?? new FakeAuditTrail(journal), new FixedClock(Now));

    private static OpenCertificate Open(FakeCertificateStore store, CompanyReach reach) =>
        new(new FakeTenantContext(Company), new FakeCurrentActor(PlatformRoles.Participant, Participant.ToString()), new FakeCompanyReach(reach), store,
            new FakeCertificateDocuments());

    private static LearningActor Actor(FakeCurrentActor? actor = null) =>
        new(new FakeTenantContext(Company), actor ?? new FakeCurrentActor(PlatformRoles.Participant, Participant.ToString()));

    private static CertificateCandidate Candidate(Guid training, bool concluded, DateTimeOffset issuedAt = default, DateTimeOffset startsAt = default) =>
        new(new ParticipationCertificate(issuedAt == default ? Guid.Empty : Guid.NewGuid(), Company, Participant, training, "Ana", "Cedro", "SIPAT",
            startsAt, startsAt.AddDays(5), 60_000, issuedAt, false, string.Empty), 5, concluded ? 5 : 4, concluded);
}
