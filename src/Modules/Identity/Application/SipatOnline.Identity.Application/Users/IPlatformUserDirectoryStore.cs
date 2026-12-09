using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

public interface IPlatformUserDirectoryStore
{
    Task<IReadOnlyList<PlatformCompanyOverview>> ListCompaniesByEmployeeCountAsync(
        CancellationToken cancellationToken);

    Task<PlatformCompanyEmployeePage?> ListCompanyEmployeesAsync(
        Guid tenantId,
        PeopleScope scope,
        string? search,
        bool includeInactive,
        int offset,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Activates or deactivates people of one company. Returns the ids whose state really changed, or null when the company does not exist. It fails, changing nobody,
    /// when the ones coming back do not fit in the company's people limit, or when it would be left without an active administrator.
    /// </summary>
    Task<Result<IReadOnlyList<Guid>>?> SetEmployeesActiveAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> userIds,
        bool isActive,
        CancellationToken cancellationToken);

    Task<PlatformUserDirectoryPage> ListAsync(
        Guid? tenantId,
        string? search,
        string? role,
        int offset,
        int limit,
        CancellationToken cancellationToken);
}

public sealed record PlatformCompanyOverview(
    Guid Id,
    string Key,
    string Name,
    bool IsActive,
    DateTimeOffset CreatedAt,
    int EmployeeCount,
    int AdministratorCount,
    int TotalUserCount,
    string Plan = nameof(CompanyPlan.Diamante),
    // the company's portal logo, so the operator recognizes it in the list; null when it has none
    string? LogoReference = null,
    // how many participants the company may have, as it was sold; null is no limit
    int? MaxPeople = null,
    // the company has the 3D character on, as every company starts; off, each person's avatar is its picture
    bool Avatar3d = false);

public sealed record PlatformCompanyEmployeePage(
    Guid CompanyId,
    string CompanyKey,
    string CompanyName,
    IReadOnlyList<PlatformCompanyEmployeeSummary> Items,
    int Offset,
    int Limit,
    int TotalCount);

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

public sealed record PlatformEmployeeStatusChange(int Requested, int Changed);
