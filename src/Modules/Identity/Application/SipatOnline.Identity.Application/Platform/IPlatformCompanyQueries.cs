using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>Every company, the ones with most collaborators first.</summary>
public interface IPlatformCompanyQueries
{
    Task<IReadOnlyList<PlatformCompanyOverview>> ByEmployeeCountAsync(CancellationToken cancellationToken);
}
