using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates.Archive;

/// <summary>Where a certificate is in the archive (null: not saved yet), and what says where it should be.</summary>
public sealed class CertificatePlace
{
    public Guid Id { get; init; }

    public Guid TenantId { get; init; }

    public string? ArchiveKey { get; init; }

    public DateTimeOffset IssuedAt { get; init; }

    public string EventTitle { get; init; } = string.Empty;

    public string CompanyKey { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string EmployeeIdentifier { get; init; } = string.Empty;

    public string? UnitName { get; init; }

    public string? SectorName { get; init; }

    /// <summary>The place of its person now.</summary>
    public string Current => CertificateArchivePath.For(CompanyKey, UnitName, SectorName, DisplayName, EmployeeIdentifier, IssuedAt, EventTitle, Id);
}
