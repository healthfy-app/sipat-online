namespace SipatOnline.Identity.Infrastructure.Platform;

internal sealed record CompanyEmployeeRow(
    Guid Id,
    string LoginIdentifier,
    string DisplayName,
    bool IsActive,
    string? UnitName,
    string? SectorName,
    Guid? UnitId);
