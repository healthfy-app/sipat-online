using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

public sealed class ParticipantCertificateTests
{
    private readonly CertificateScene scene = new();

    [Fact]
    public async Task A_concluded_training_gives_its_certificate_and_the_audit_line_after_it()
    {
        var training = scene.Give(watched: 5);
        var audit = new FakeAuditTrail(scene.Journal);

        var issued = await Issue(audit).HandleAsync(new(training), CancellationToken.None);

        Assert.Equal((training, CertificateScene.Now), (issued.Value.SipatEventId, issued.Value.IssuedAt));
        Assert.NotEqual(Guid.Empty, issued.Value.Id);
        Assert.Equal(["issue", "audit:learning.certificate.requested"], scene.Journal);
        Assert.Equal(issued.Value.Id.ToString("D"), Assert.Single(audit.Records).SubjectId);
    }

    [Fact]
    public async Task A_certificate_already_issued_is_given_back_as_it_is()
    {
        var training = scene.Give(watched: 5);
        var certificate = scene.Issue(training);

        Assert.Same(certificate, (await Issue().HandleAsync(new(training), CancellationToken.None)).Value);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Refuses_what_was_not_concluded_and_what_is_not_theirs()
    {
        var training = scene.Give(watched: 4);

        Assert.Equal(CertificateErrors.Pending, (await Issue().HandleAsync(new(training), CancellationToken.None)).Error);
        Assert.Equal(CertificateErrors.TrainingNotFound, (await Issue().HandleAsync(new(Guid.NewGuid()), CancellationToken.None)).Error);
        Assert.Equal(LearningErrors.NotParticipant, (await Issue(actor: FakeCurrentActor.Administrator).HandleAsync(new(training), CancellationToken.None)).Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task The_page_lists_the_latest_training_first_and_the_certificate_only_once_issued()
    {
        var older = scene.Give(watched: 5, startsAt: CertificateScene.Now.AddYears(-1));
        var latest = scene.Give(watched: 5);
        scene.Issue(older);

        var page = (await new ListCertificates(scene.Actor(), scene.Candidates).HandleAsync(new(), CancellationToken.None)).Value;

        Assert.Equal([(latest, false), (older, true)], page.Select(item => (item.SipatEventId, item.Certificate is not null)));
    }

    [Fact]
    public async Task Who_administrates_opens_the_certificates_of_the_people_they_reach_and_no_others()
    {
        var unit = Guid.NewGuid();
        var certificate = scene.Issue(Guid.NewGuid());
        scene.Store.Kept.Add(new(certificate, null));

        var opened = await Open(CompanyReach.Coordinator([unit])).HandleAsync(new(certificate.Id), CancellationToken.None);
        Assert.Equal($"certificado-sipat-{certificate.Id:N}.pdf", opened.Value.FileName);
        Assert.Equal([unit], scene.Store.Others!.Units);

        await Open(CompanyReach.Administrator).HandleAsync(new(certificate.Id), CancellationToken.None);
        Assert.True(scene.Store.Others!.IsEveryone);

        // a collaborator, and the operation outside its own pages, only their own
        await Open(CompanyReach.Collaborator).HandleAsync(new(certificate.Id), CancellationToken.None);
        Assert.Null(scene.Store.Others);
        await Open(CompanyReach.Operation).HandleAsync(new(certificate.Id), CancellationToken.None);
        Assert.Null(scene.Store.Others);

        Assert.Equal(CertificateErrors.NotFound, (await Open(CompanyReach.Administrator).HandleAsync(new(Guid.NewGuid()), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task The_round_of_the_worker_counts_only_what_it_issued()
    {
        var (concluded, notAnyMore) = (scene.Give(watched: 5), scene.Give(watched: 3));
        var (tenant, person, finished) = (scene.Participant.Tenant.Value, scene.Participant.Id, CertificateScene.Now.AddDays(-1));
        scene.Store.Pending.AddRange([new(tenant, person, concluded, finished), new(tenant, person, notAnyMore, CertificateScene.Now)]);

        Assert.Equal(1, await scene.AutoIssuer.IssuePendingAsync(CancellationToken.None));
        // the date on it is the day the last video was finished
        Assert.Equal((concluded, finished), (scene.Store.Issued.Single().SipatEventId, scene.Store.Issued.Single().IssuedAt));
    }

    [Fact]
    public async Task Someone_whose_records_cannot_be_read_does_not_hold_the_others_back()
    {
        var training = scene.Give(watched: 5);
        var (tenant, person, unreadable) = (scene.Participant.Tenant.Value, scene.Participant.Id, Guid.NewGuid());
        scene.Store.Unreadable = unreadable;
        scene.Store.Pending.AddRange([new(tenant, unreadable, training, CertificateScene.Now.AddDays(-2)), new(tenant, person, training, CertificateScene.Now)]);

        Assert.Equal(1, await scene.AutoIssuer.IssuePendingAsync(CancellationToken.None));

        Assert.Equal(person, Assert.Single(scene.Store.Issued).ParticipantId);
        Assert.Equal([unreadable], scene.Archive.Failures);
    }

    private IssueCertificate Issue(FakeAuditTrail? audit = null, FakeCurrentActor? actor = null) =>
        new(scene.Actor(actor), scene.Candidates, scene.Issuing, audit ?? new FakeAuditTrail(scene.Journal), new FixedClock(CertificateScene.Now));

    private OpenCertificate Open(CompanyReach reach) =>
        new(scene.Actor(), new FakeCompanyReach(reach), scene.Store, scene.Opening);
}
