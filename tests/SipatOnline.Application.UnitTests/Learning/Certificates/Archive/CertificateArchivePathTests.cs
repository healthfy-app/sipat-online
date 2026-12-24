using SipatOnline.Learning.Application.Certificates.Archive;

namespace SipatOnline.Application.UnitTests.Learning.Certificates.Archive;

public sealed class CertificateArchivePathTests
{
    [Fact]
    public void The_place_follows_the_unit_the_sector_and_the_person()
    {
        Assert.Equal("certificados/cedro/matriz-sul/tecnologia-da-informacao/joao-d-avila-123-4/2026-12-11/sipat-2026-0a1b2c3d.pdf",
            Place("Matriz Sul", "Tecnologia da Informação", "João D'Ávila", "123.4", "SIPAT 2026").Current);
        Assert.StartsWith("certificados/cedro/sem-unidade/sem-setor/", Place(null, null, "João", "1", "SIPAT").Current, StringComparison.Ordinal);
    }

    private static CertificatePlace Place(string? unit, string? sector, string person, string login, string training) => new()
    {
        Id = Guid.Parse("0a1b2c3d-0000-4000-8000-000000000001"),
        CompanyKey = "cedro",
        UnitName = unit,
        SectorName = sector,
        DisplayName = person,
        EmployeeIdentifier = login,
        IssuedAt = new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero),
        EventTitle = training,
    };
}
