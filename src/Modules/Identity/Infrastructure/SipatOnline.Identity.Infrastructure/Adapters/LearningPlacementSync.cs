using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>
/// The trainings follow the people who changed unit or sector. Calls Learning's distribution until Learning publishes its
/// contract (phase 3d, ADR 0002).
/// </summary>
public sealed class LearningPlacementSync(AssignmentDelivery distribution) : IPlacementSync
{
    public async Task<PlacementTrainings> ChangedAsync(
        TenantId tenantId,
        IReadOnlyCollection<PlacementMove> moved,
        CancellationToken cancellationToken)
    {
        var sync = await distribution.PlacementChangedAsync(
            tenantId.Value,
            moved.Select(move => new PlacementBefore(move.ParticipantId, move.UnitId, move.SectorId)).ToArray(),
            cancellationToken);
        return new PlacementTrainings(sync.Added, sync.Removed, sync.ReceivedTrainings);
    }
}
