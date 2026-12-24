using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The accounts of every company, or of one, by company and name.</summary>
public interface IPlatformUserQueries
{
    Task<Page<PlatformUserSummary>> PageAsync(PlatformUserSearch search, CancellationToken cancellationToken);
}
