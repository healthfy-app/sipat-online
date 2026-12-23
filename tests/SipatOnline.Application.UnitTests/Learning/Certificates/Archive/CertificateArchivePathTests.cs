using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates.Archive;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Certificates.Archive;

public sealed class CertificateArchivePathTests
{
    [Fact]
    public void The_place_follows_the_unit_the_sector_and_the_person()
    {
        var certificate = Guid.Parse("0a1b2c3d-0000-4000-8000-000000000001");
        var issuedAt = new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);

        Assert.Equal("certificados/cedro/matriz-sul/tecnologia-da-informacao/joao-d-avila-123-4/2026-12-11/sipat-2026-0a1b2c3d.pdf",
            CertificateArchivePath.For("cedro", "Matriz Sul", "Tecnologia da Informação", "João D'Ávila", "123.4", issuedAt, "SIPAT 2026", certificate));
        Assert.StartsWith("certificados/cedro/sem-unidade/sem-setor/",
            CertificateArchivePath.For("cedro", null, null, "João", "1", issuedAt, "SIPAT", certificate), StringComparison.Ordinal);
    }
}
