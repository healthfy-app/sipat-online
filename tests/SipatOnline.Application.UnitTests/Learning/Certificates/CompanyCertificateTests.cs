using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Certificates;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.CompanyCertificates;

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

public sealed class CompanyCertificateTests
{
    private static readonly Guid Unit = Guid.NewGuid();
    private static readonly CertificatesZipQuery Everyone = new(new(PeopleScope.Everyone, Search: "ana"));
    private readonly CertificateScene scene = new();

    [Fact]
    public async Task The_file_has_what_the_page_shows_of_the_units_of_whoever_asks()
    {
        var certificates = new FakeCompanyCertificates(3);

        Assert.True((await Download(certificates).HandleAsync(Everyone, CancellationToken.None)).IsSuccess);

        Assert.Equal(DownloadCertificates.Maximum + 1, certificates.Limit);
        Assert.Equal([Unit], certificates.Scope!.Units);
        Assert.Equal("ana", certificates.Filter!.Search);
    }

    [Fact]
    public async Task There_is_a_limit_and_no_empty_file()
    {
        Assert.True((await Download(new(DownloadCertificates.Maximum)).HandleAsync(Everyone, CancellationToken.None)).IsSuccess);
        Assert.Equal(CompanyCertificateErrors.TooManyToDownload(DownloadCertificates.Maximum),
            (await Download(new(DownloadCertificates.Maximum + 1)).HandleAsync(Everyone, CancellationToken.None)).Error);
        Assert.Equal(CompanyCertificateErrors.NothingToDownload, (await Download(new(0)).HandleAsync(Everyone, CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Someone_out_of_reach_does_not_exist()
    {
        var reached = Guid.NewGuid();
        var list = new ListPersonCertificates(Administration(Guid.NewGuid()), new FakeReach(new HashSet<Guid> { reached }), new FakeCompanyCertificates(1));

        Assert.True((await list.HandleAsync(new(reached, null), CancellationToken.None)).IsSuccess);
        Assert.Equal(LearningErrors.ReportedPersonNotFound, (await list.HandleAsync(new(Guid.NewGuid(), null), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task Outside_a_company_the_pages_are_refused()
    {
        var actor = Administration(null);
        var reach = new FakeCompanyReach(CompanyReach.Administrator);
        var certificates = new FakeCompanyCertificates(1);

        Assert.Equal(LearningErrors.TenantRequired, (await new DownloadCertificates(actor, reach, certificates, Bundle).HandleAsync(Everyone, CancellationToken.None)).Error);
        Assert.Equal(LearningErrors.TenantRequired, (await new ListCompanyCertificates(actor, reach, certificates).HandleAsync(new(PeopleScope.Everyone), CancellationToken.None)).Error);
        Assert.Equal(LearningErrors.TenantRequired,
            (await new ListPersonCertificates(actor, new FakeReach(new HashSet<Guid>()), certificates).HandleAsync(new(Guid.NewGuid(), null), CancellationToken.None)).Error);
    }

    private CertificateBundle Bundle => new(scene.Store, scene.Decoration, scene.Opening, new FakeZipWriter());

    private DownloadCertificates Download(FakeCompanyCertificates certificates) =>
        new(Administration(Guid.NewGuid()), new FakeCompanyReach(CompanyReach.Coordinator([Unit])), certificates, Bundle);

    private static LearningActor Administration(Guid? company) => new(new FakeTenantContext(company), FakeCurrentActor.Administrator);
}
