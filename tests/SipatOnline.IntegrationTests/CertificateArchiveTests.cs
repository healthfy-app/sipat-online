using SipatOnline.Learning.Application.CompanyCertificates;
using SipatOnline.Learning.Infrastructure.Certificates.Archive;

namespace SipatOnline.IntegrationTests;

/// <summary>Where the PDFs of the certificates are kept, and their names in "Baixar todos". No database.</summary>
public sealed class CertificateArchiveTests
{
    private static readonly Guid Certificate = Guid.Parse("0a1b2c3d-0000-4000-8000-000000000001");

    [Fact]
    public void The_place_follows_the_unit_the_sector_and_the_person()
    {
        var issuedAt = new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);

        Assert.Equal("certificados/cedro/matriz-sul/tecnologia-da-informacao/joao-d-avila-123-4/2026-12-11/sipat-2026-0a1b2c3d.pdf",
            CertificateArchivePath.For("cedro", "Matriz Sul", "Tecnologia da Informação", "João D'Ávila", "123.4", issuedAt, "SIPAT 2026", Certificate));
        Assert.StartsWith("certificados/cedro/sem-unidade/sem-setor/",
            CertificateArchivePath.For("cedro", null, null, "João", "1", issuedAt, "SIPAT", Certificate), StringComparison.Ordinal);
    }

    [Fact]
    public void In_the_zip_no_name_is_used_twice_and_none_leaves_its_folder()
    {
        var names = new CertificateZipNames();

        Assert.Equal("Matriz/Ana - SIPAT.pdf", names.Of(Entry("Ana", "Matriz")));
        Assert.Equal("Matriz/ana - SIPAT - 0a1b2c3d.pdf", names.Of(Entry("ana", "Matriz")));
        Assert.Equal("Sem unidade/Ana - SIPAT.pdf", names.Of(Entry("Ana", null)));
        Assert.Equal("..-..-fora/Ana - SIPAT.pdf", names.Of(Entry("Ana", "../../fora")));
    }

    [Fact]
    public void The_pace_of_the_worker_needs_a_pause_shorter_than_its_rounds()
    {
        Assert.True(new CertificateArchiveOptions().IsValid);
        Assert.False(new CertificateArchiveOptions { Pause = TimeSpan.Zero }.IsValid);
        Assert.False(new CertificateArchiveOptions { Pause = TimeSpan.FromHours(1) }.IsValid);
        Assert.False(new CertificateArchiveOptions { FullSweep = TimeSpan.FromMinutes(1) }.IsValid);
    }

    private static CertificateZipEntry Entry(string person, string? unit) => new(Certificate, person, "SIPAT", unit, null);
}
