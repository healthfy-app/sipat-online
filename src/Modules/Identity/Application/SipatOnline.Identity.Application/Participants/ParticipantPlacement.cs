using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Participants;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// Where people work, the same way for one person and for many: which unit or sector may be given, the trainings that
/// follow whoever moves, and who is now away from a unit they coordinate.
/// </summary>
public sealed class ParticipantPlacement(ICompanyPlaces places, IPlacementSync trainings, IParticipantProfileQueries queries)
{
    /// <summary>
    /// Why someone cannot go to this unit and this sector, or null. A coordinator moves people only among their own units, and
    /// only to the sectors those have; what the person already has stays even if it was put away since.
    /// </summary>
    public async Task<DomainError?> RefusalAsync(
        TenantId tenant,
        CompanyReach reach,
        PlacementMove from,
        PlacementMove to,
        CancellationToken cancellationToken)
    {
        if (!reach.Covers(to.UnitId)) return ParticipantErrors.NotYourUnit;
        if (to.UnitId != from.UnitId && await UnitRefusalAsync(tenant, reach, to.UnitId, cancellationToken) is { } unit) return unit;
        return to.SectorId == from.SectorId ? null : await SectorRefusalAsync(tenant, reach, to.UnitId, to.SectorId, cancellationToken);
    }

    /// <summary>Why this unit cannot be given, or null: a coordinator gives only their own, and cannot leave anyone without one.</summary>
    public async Task<DomainError?> UnitRefusalAsync(TenantId tenant, CompanyReach reach, Guid? unitId, CancellationToken cancellationToken)
    {
        if (!reach.Covers(unitId)) return ParticipantErrors.NotYourUnit;
        return unitId is not { } unit || await places.UnitListedAsync(tenant, unit, cancellationToken) ? null : ParticipantErrors.UnitNotListed;
    }

    /// <summary>Why this sector cannot be given, or null: a coordinator gives only the ones of the unit, when there is one, or of theirs.</summary>
    public async Task<DomainError?> SectorRefusalAsync(
        TenantId tenant,
        CompanyReach reach,
        Guid? unitId,
        Guid? sectorId,
        CancellationToken cancellationToken) =>
        sectorId is not { } sector || await places.SectorOfferedAsync(tenant, SectorChoice.Units(reach, unitId), sector, cancellationToken)
            ? null
            : ParticipantErrors.SectorNotListed;

    /// <summary>The trainings of where they are now come, and the untouched ones that were only for where they were go.</summary>
    public Task<PlacementTrainings> FollowAsync(TenantId tenant, IReadOnlyCollection<PlacementMove> moved, CancellationToken cancellationToken) =>
        trainings.ChangedAsync(tenant, moved, cancellationToken);

    /// <summary>The ones of these people who coordinate some unit that is not the one they are of now.</summary>
    public Task<IReadOnlyList<MovedCoordinator>> CoordinatingElsewhereAsync(
        TenantId tenant,
        IReadOnlyCollection<Guid> moved,
        CancellationToken cancellationToken) =>
        queries.MovedCoordinatorsAsync(tenant, moved, cancellationToken);
}
