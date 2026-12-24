using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Participants;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// What else happens when people change unit or sector: they get the live trainings of where they are now, and lose the
/// ones they only had for being where they were, unless they already started them.
/// </summary>
public interface IPlacementSync
{
    Task<PlacementTrainings> ChangedAsync(TenantId tenantId, IReadOnlyCollection<PlacementMove> moved, CancellationToken cancellationToken);
}
