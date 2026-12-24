using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// Puts many people at once in a unit or a sector, or takes it off. Who is not theirs to change stays where they are; the
/// ones who moved get the trainings of where they go.
/// </summary>
public sealed class ChangeParticipantsPlacement(
    CompanyPeopleAccess people,
    IParticipantRecordStore store,
    IParticipantProfileQueries queries,
    IPlacementSync placement,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChangeParticipantsPlacementCommand, PlacementResult>
{
    public const int MaximumPeople = 2000;
    private const string UnitField = "unit";
    private const string SectorField = "sector";

    public async Task<Result<PlacementResult>> HandleAsync(ChangeParticipantsPlacementCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<PlacementResult>.Failure(manager.Error);
        var (tenant, reach, me) = manager.Value;
        var ids = (command.UserIds ?? []).Distinct().ToList();
        if (ids.Count > MaximumPeople) return Result<PlacementResult>.Failure(ParticipantErrors.TooManyPeople);
        var isUnit = string.Equals(command.Field, UnitField, StringComparison.Ordinal);
        if (!isUnit && !string.Equals(command.Field, SectorField, StringComparison.Ordinal))
            return Result<PlacementResult>.Failure(ParticipantErrors.FieldRequired);
        if (await PlaceRefusalAsync(tenant, reach, isUnit, command.ValueId, cancellationToken) is { } refusal)
            return Result<PlacementResult>.Failure(refusal);

        var found = await store.PlacedAsync(tenant, reach.Narrow(PeopleScope.Everyone), ids, cancellationToken);
        // who is not theirs to change stays where they are, and who is already there does not move
        var moved = found
            .Where(person => reach.Over(person.Level, person.UnitId, person.Id == me) >= AccountPower.Record)
            .Where(person => (isUnit ? person.UnitId : person.SectorId) != command.ValueId)
            .Select(person => new PlacementMove(person.Id, person.UnitId, person.SectorId))
            .ToArray();
        if (moved.Length == 0) return Result<PlacementResult>.Success(new PlacementResult(0, 0, 0, []));

        var movedIds = moved.Select(move => move.ParticipantId).ToArray();
        // the places and the trainings in one transaction: a delivery that fails leaves everyone where they were
        var placed = await audited.RunAsync(
            async token =>
            {
                await store.PlaceAsync(tenant, movedIds, isUnit ? PlacementField.Unit : PlacementField.Sector, command.ValueId, token);
                return Result<PlacementTrainings>.Success(await placement.ChangedAsync(tenant, moved, token));
            },
            _ => lines.Accounts(tenant, UserAuditActions.PlacementChanged, $"{(isUnit ? UnitField : SectorField)}:{moved.Length}"),
            cancellationToken);
        if (!placed.IsSuccess) return Result<PlacementResult>.Failure(placed.Error);
        var trainings = placed.Value;

        return Result<PlacementResult>.Success(new PlacementResult(
            moved.Length,
            trainings.Added,
            trainings.Removed,
            trainings.ReceivedTrainings,
            isUnit ? await queries.MovedCoordinatorsAsync(tenant, movedIds, cancellationToken) : []));
    }

    /// <summary>Why the unit or the sector cannot be given, or null: a coordinator gives only their own units.</summary>
    private async Task<DomainError?> PlaceRefusalAsync(
        TenantId tenant,
        CompanyReach reach,
        bool isUnit,
        Guid? valueId,
        CancellationToken cancellationToken)
    {
        if (isUnit && !reach.Covers(valueId)) return ParticipantErrors.NotYourUnit;
        if (valueId is not { } value) return null;
        if (isUnit) return await store.UnitListedAsync(tenant, value, cancellationToken) ? null : ParticipantErrors.UnitNotListed;
        return await store.SectorOfferedAsync(tenant, SectorChoice.Units(reach, null), value, cancellationToken)
            ? null
            : ParticipantErrors.SectorNotListed;
    }
}
