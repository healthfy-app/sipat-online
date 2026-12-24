using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The companies of the platform, as the operation sees them.</summary>
public interface IPlatformCompanyQueries
{
    Task<bool> ExistsAsync(TenantId companyId, CancellationToken cancellationToken);

    /// <summary>One company, active or not; null when there is none.</summary>
    Task<PlatformCompanyReference?> FindAsync(TenantId companyId, CancellationToken cancellationToken);

    /// <summary>One company as the list shows it, active or not; null when there is none.</summary>
    Task<PlatformCompanyOverview?> OverviewAsync(TenantId companyId, CancellationToken cancellationToken);

    /// <summary>Every company, the ones with most collaborators first.</summary>
    Task<IReadOnlyList<PlatformCompanyOverview>> ByEmployeeCountAsync(CancellationToken cancellationToken);
}
