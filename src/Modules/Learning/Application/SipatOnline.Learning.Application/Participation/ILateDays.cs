using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// The safety net of the participant's home: someone who became a participant after a training went live (an admin, a
/// person put back, a training published after its days) gets the days that are for them on the next visit. Costs one
/// query when nothing is missing, which is almost always.
/// </summary>
public interface ILateDays
{
    Task GiveAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken);
}
