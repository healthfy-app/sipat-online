using SipatOnline.Application.UnitTests.Learning.Fakes;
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

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

public sealed class CertificateCandidatesTests
{
    [Fact]
    public async Task A_training_is_added_up_over_its_days_and_the_extras_never_count()
    {
        var scene = new CertificateScene();
        scene.Give(watched: 5);

        var candidate = Assert.Single(await ListAsync(scene));

        Assert.Equal((5, 5, true, false), (candidate.TotalCourses, candidate.CompletedCourses, candidate.IsEligible, candidate.IsIssued));
        Assert.Equal((300_000L, "Ana", "Cedro"), (candidate.Snapshot.DurationMilliseconds, candidate.Snapshot.ParticipantName, candidate.Snapshot.CompanyName));
        Assert.Equal(["Dia 1", "Dia 2", "Dia 3", "Dia 4", "Dia 5"], candidate.Snapshot.Courses);
        Assert.Equal(5, candidate.Snapshot.CompletionBasis.Split(';').Length);
    }

    [Theory]
    [InlineData(CompanyPlan.Prata, false)]
    [InlineData(CompanyPlan.Ouro, true)]
    public async Task Only_the_personalized_certificate_has_the_logo_and_the_pictures_of_the_company(CompanyPlan plan, bool personalized)
    {
        var scene = new CertificateScene { Plan = plan };
        scene.Templates.Current = new StoredCertificateTemplate(Guid.NewGuid(), new CertificateTemplate(null, null, null));
        scene.Give(watched: 1);

        var certificate = Assert.Single(await ListAsync(scene)).Snapshot;

        Assert.Equal(personalized, certificate.CompanyLogo is not null);
        Assert.Equal(personalized ? scene.Templates.Current.Id : null, certificate.TemplateId);
    }

    [Fact]
    public async Task A_training_that_is_not_out_gives_nothing_unless_it_already_gave()
    {
        var scene = new CertificateScene();
        scene.Give(watched: 5, published: false);
        Assert.Empty(await ListAsync(scene));

        var cancelled = scene.Give(watched: 5, published: false);
        var certificate = scene.Issue(cancelled);
        var candidate = Assert.Single(await ListAsync(scene));
        Assert.Same(certificate, candidate.Snapshot);
        Assert.False(candidate.IsEligible);
    }

    [Fact]
    public async Task The_certificate_of_a_training_that_is_not_theirs_any_more_stays_with_them()
    {
        var scene = new CertificateScene();
        var current = scene.Give(watched: 2);
        var historical = scene.Issue(Guid.NewGuid());

        var candidates = await ListAsync(scene);

        Assert.Equal([current, historical.SipatEventId], candidates.Select(candidate => candidate.Snapshot.SipatEventId));
        Assert.Equal((0, true), (candidates[1].TotalCourses, candidates[1].IsIssued));
    }

    [Fact]
    public async Task A_sample_video_makes_the_certificate_a_demonstration()
    {
        var scene = new CertificateScene();
        scene.Give(watched: 5, reference: CertificateRules.DemonstrationReference + "x");

        Assert.True(Assert.Single(await ListAsync(scene)).Snapshot.IsDemonstration);
    }

    private static Task<IReadOnlyList<CertificateCandidate>> ListAsync(CertificateScene scene) =>
        scene.Candidates.ListAsync(scene.Participant.Tenant.Value, scene.Participant.Id, CancellationToken.None);
}
