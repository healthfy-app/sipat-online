using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The companies of the platform, as the operation sees them.</summary>
public interface IPlatformCompanyQueries
{
    Task<bool> ExistsAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>Every company, the ones with most collaborators first.</summary>
    Task<IReadOnlyList<PlatformCompanyOverview>> ByEmployeeCountAsync(CancellationToken cancellationToken);
}
