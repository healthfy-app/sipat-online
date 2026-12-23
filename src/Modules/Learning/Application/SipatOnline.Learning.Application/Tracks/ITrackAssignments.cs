using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Assignments;

namespace SipatOnline.Learning.Application.Tracks;

/// <summary>Who was given each day.</summary>
public interface ITrackAssignments
{
    /// <summary>Whether this is an active person of the company who takes trainings.</summary>
    Task<bool> IsActiveParticipantAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken);

    Task<bool> IsAssignedAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken);

    void Add(LearningAssignment assignment);
}
