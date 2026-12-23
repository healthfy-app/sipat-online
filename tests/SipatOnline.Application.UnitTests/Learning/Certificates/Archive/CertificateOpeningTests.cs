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

namespace SipatOnline.Application.UnitTests.Learning.Certificates.Archive;

public sealed class CertificateOpeningTests
{
    private const string Key = "certificados/cedro/ana.pdf";
    private readonly CertificateScene scene = new();

    [Fact]
    public async Task Hands_over_the_pdf_of_the_archive_and_draws_the_one_not_saved_yet()
    {
        scene.Archive.Saved[Key] = "as it was saved";

        Assert.Equal("saved as it was saved", await OpenAsync(Key));
        Assert.Equal("Ana:0", await OpenAsync(null));
        Assert.Equal("Ana:0", await OpenAsync("certificados/cedro/sumiu.pdf"));
    }

    [Fact]
    public async Task One_that_got_a_picture_later_is_drawn_with_it()
    {
        scene.Archive.Saved[Key] = "as it was saved";
        scene.Templates.Current = new(Guid.NewGuid(), new(new CertificateLogo([1], "image/png"), null, null));

        Assert.Equal("Ana:1", await OpenAsync(Key));
    }

    [Fact]
    public async Task The_archive_out_of_reach_does_not_keep_the_person_from_their_certificate()
    {
        scene.Archive.IsDown = true;

        Assert.Equal("Ana:0", await OpenAsync(Key));
        Assert.Single(scene.Archive.Failures);
    }

    private async Task<string> OpenAsync(string? key) => await FakeCertificateArchive.ReadAsync(
        await scene.Opening.OpenAsync(new KeptCertificate(scene.Issue(Guid.NewGuid()), key), CancellationToken.None));
}
