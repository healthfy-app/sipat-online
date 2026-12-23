using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Application.CompanyCertificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

public sealed class CertificateBundleTests
{
    private static readonly Guid Certificate = Guid.Parse("0a1b2c3d-0000-4000-8000-000000000001");
    private readonly CertificateScene scene = new();
    private readonly FakeZipWriter zip = new();

    [Fact]
    public async Task Each_certificate_goes_in_the_folder_of_its_unit_and_the_pictures_of_a_template_are_read_once()
    {
        var template = new StoredCertificateTemplate(Guid.NewGuid(), new(new CertificateLogo([1], "image/png"), null, null));
        scene.Templates.Before.Add(template);
        var (first, second) = (Keep(template.Id), Keep(template.Id));

        await Bundle.OpenAsync(Guid.NewGuid(), [Entry(first, "Matriz"), Entry(second, "Filial"), Entry(Guid.NewGuid(), "Matriz")], CancellationToken.None);

        // the third does not exist any more
        Assert.Equal([("Matriz/Ana - SIPAT.pdf", "Ana:1"), ("Filial/Ana - SIPAT.pdf", "Ana:1")], zip.Files);
        Assert.Equal(1, scene.Templates.Reads);
    }

    [Fact]
    public void No_name_is_used_twice_and_none_leaves_its_folder()
    {
        var names = new CertificateZipNames();

        Assert.Equal("Matriz/Ana - SIPAT.pdf", names.Of(Entry(Certificate, "Matriz")));
        Assert.Equal("Matriz/ana - SIPAT - 0a1b2c3d.pdf", names.Of(Entry(Certificate, "Matriz", "ana")));
        Assert.Equal("Sem unidade/Ana - SIPAT.pdf", names.Of(Entry(Certificate, null)));
        Assert.Equal("..-..-fora/Ana - SIPAT.pdf", names.Of(Entry(Certificate, "../../fora")));
    }

    private CertificateBundle Bundle => new(scene.Store, scene.Decoration, scene.Opening, zip);

    private Guid Keep(Guid template)
    {
        var certificate = scene.Issue(Guid.NewGuid(), template: template);
        scene.Store.Kept.Add(new KeptCertificate(certificate, null));
        return certificate.Id;
    }

    private static CertificateZipEntry Entry(Guid id, string? unit, string person = "Ana") => new(id, person, "SIPAT", unit, null);
}
