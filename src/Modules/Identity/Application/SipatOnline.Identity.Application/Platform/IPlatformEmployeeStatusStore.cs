using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

public interface IPlatformEmployeeStatusStore
{
    /// <summary>
    /// Activates or deactivates people of one company. Returns the ids whose state really changed, or null when the company
    /// does not exist. It fails, changing nobody, when the ones coming back do not fit in the company's people limit, or when
    /// it would be left without an active administrator.
    /// </summary>
    Task<Result<IReadOnlyList<Guid>>?> SetActiveAsync(Guid tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken);
}
