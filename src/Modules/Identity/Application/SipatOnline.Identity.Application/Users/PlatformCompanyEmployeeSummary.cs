using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Users;

public sealed record PlatformCompanyEmployeeSummary(
    Guid Id,
    string LoginIdentifier,
    string DisplayName,
    bool IsActive,
    int ProgressPercentage,
    int CompletedLessonCount,
    int LessonCount,
    // where the person is; null when they are of no unit (or sector)
    string? UnitName = null,
    string? SectorName = null,
    CompanyLevel Level = CompanyLevel.Collaborator,
    Guid? UnitId = null);
