using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Certificates.Archive;

public sealed class CertificateArchiverTests
{
    private readonly CertificateScene scene = new();
    private readonly FakeCertificatePlaces places;

    public CertificateArchiverTests() => places = new(scene.Participant.Tenant.Value, CertificateScene.Now);

    [Fact]
    public async Task A_new_certificate_is_saved_and_one_of_someone_who_changed_sector_is_moved_only_by_the_full_check()
    {
        var fresh = Place(null);
        var moved = Place("certificados/cedro/antigo.pdf");
        scene.Archive.Saved["certificados/cedro/antigo.pdf"] = "the one kept";

        Assert.Equal(1, await Archiver.ArchiveAsync(everyCertificate: false, CancellationToken.None));
        Assert.Equal("Ana:0", scene.Archive.Saved[fresh.Current]);

        Assert.Equal(1, await Archiver.ArchiveAsync(everyCertificate: true, CancellationToken.None));
        // moved as it was, not drawn again
        Assert.Equal("the one kept", scene.Archive.Saved[moved.Current]);
        Assert.Equal(2, scene.Archive.Saved.Count);

        Assert.Equal(0, await Archiver.ArchiveAsync(everyCertificate: true, CancellationToken.None));
    }

    [Fact]
    public async Task One_that_fails_does_not_hold_the_others_back()
    {
        var broken = Place(null, kept: false);
        Place(null);

        Assert.Equal(1, await Archiver.ArchiveAsync(everyCertificate: false, CancellationToken.None));
        Assert.Null(places[broken.Id].ArchiveKey);

        scene.Archive.IsDown = true;
        var other = Place(null);
        Assert.Equal(0, await Archiver.ArchiveAsync(everyCertificate: false, CancellationToken.None));
        Assert.Equal([other.Id], scene.Archive.Failures);
    }

    [Fact]
    public async Task Without_an_archive_there_is_nothing_to_do()
    {
        Place(null);
        scene.Archive.IsAvailable = false;

        Assert.Equal(0, await Archiver.ArchiveAsync(everyCertificate: true, CancellationToken.None));
        Assert.Empty(scene.Archive.Saved);
    }

    [Fact]
    public async Task The_round_checks_every_place_at_start_and_then_once_in_a_while()
    {
        var clock = new SteppedClock(CertificateScene.Now);
        var sweep = new CertificateSweep(clock, TimeSpan.FromDays(1));
        var round = new CertificateRound(new CertificateAutoIssuer(scene.Store, scene.Issuing), Archiver, scene.Archive, sweep, scene.Archive);
        Place(null);

        await round.RunAsync(CancellationToken.None);

        Assert.Equal(["placed 1"], scene.Archive.Told);
        Assert.False(sweep.IsDue);
        clock.Now += TimeSpan.FromDays(1);
        Assert.True(sweep.IsDue);
    }

    private CertificateArchiver Archiver => new(places, scene.Store, scene.Decoration, scene.Archive, scene.Archive, scene.Archive);

    private CertificatePlace Place(string? archiveKey, bool kept = true)
    {
        var certificate = scene.Issue(Guid.NewGuid());
        if (kept) scene.Store.Kept.Add(new KeptCertificate(certificate, archiveKey));
        return places.Add(certificate.Id, archiveKey);
    }
}
