using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Domain.Participants;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>The trainings follow the people who changed unit or sector.</summary>
public sealed class LearningPlacementSync(ITrainingDelivery delivery) : IPlacementSync
{
    public async Task<PlacementTrainings> ChangedAsync(
        TenantId tenantId,
        IReadOnlyCollection<PlacementMove> moved,
        CancellationToken cancellationToken)
    {
        var change = await delivery.MovedAsync(
            tenantId.Value,
            moved.Select(move => new PlaceBefore(move.ParticipantId, move.UnitId, move.SectorId)).ToArray(),
            cancellationToken);
        return new PlacementTrainings(change.Given, change.TakenBack, change.Received);
    }
}
