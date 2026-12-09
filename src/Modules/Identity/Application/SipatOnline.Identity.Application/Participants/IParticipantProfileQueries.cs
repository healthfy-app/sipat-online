using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>The participants' records as the screens read them.</summary>
public interface IParticipantProfileQueries
{
    /// <summary>The profiles of the participants of the company within the scope.</summary>
    Task<IReadOnlyList<ParticipantProfile>> ProfilesAsync(TenantId tenantId, PeopleScope scope, CancellationToken cancellationToken);

    /// <summary>The ones of these people who changed unit and coordinate some that is not the one they are of now.</summary>
    Task<IReadOnlyList<MovedCoordinator>> MovedCoordinatorsAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> moved,
        CancellationToken cancellationToken);
}
