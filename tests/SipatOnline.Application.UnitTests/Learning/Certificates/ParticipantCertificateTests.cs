using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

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
        Assert.Equal(CertificateErrors.NotAllowed, (await Issue(actor: FakeCurrentActor.Administrator).HandleAsync(new(training), CancellationToken.None)).Error);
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

        Assert.Equal(1, await new CertificateAutoIssuer(scene.Store, scene.Issuing).IssuePendingAsync(CancellationToken.None));
        // the date on it is the day the last video was finished
        Assert.Equal((concluded, finished), (scene.Store.Issued.Single().SipatEventId, scene.Store.Issued.Single().IssuedAt));
    }

    private IssueCertificate Issue(FakeAuditTrail? audit = null, FakeCurrentActor? actor = null) =>
        new(scene.Actor(actor), scene.Candidates, scene.Issuing, audit ?? new FakeAuditTrail(scene.Journal), new FixedClock(CertificateScene.Now));

    private OpenCertificate Open(CompanyReach reach) =>
        new(new FakeTenantContext(scene.Participant.Tenant.Value), new FakeCurrentActor(PlatformRoles.Participant, scene.Participant.Id.ToString()),
            new FakeCompanyReach(reach), scene.Store, scene.Opening);
}
