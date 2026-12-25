using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Participants;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// Puts many people at once in a unit or a sector, or takes it off. Who is not theirs to change stays where they are; the
/// ones who moved get the trainings of where they go.
/// </summary>
public sealed class ChangeParticipantsPlacement(
    CompanyPeopleAccess people,
    IParticipantRecordStore store,
    ParticipantPlacement placement,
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

        PlacementMove[] moved = [];
        Guid[] movedIds = [];
        // the places and the trainings in one transaction: a delivery that fails leaves everyone where they were
        var placed = await audited.RunAsync(
            async token =>
            {
                // held, and read where each one is now: a sheet, or somebody else moving the same people, comes before or after this
                // and never in the middle, so what is taken back is of the place each one really leaves
                var found = await store.HoldAsync(tenant, reach.Narrow(PeopleScope.Everyone), ids, token);
                // who is not theirs to change stays where they are, and who is already there does not move
                moved = found
                    .Where(person => reach.Over(person.Level, person.UnitId, person.Id == me) >= AccountPower.Record)
                    .Where(person => (isUnit ? person.UnitId : person.SectorId) != command.ValueId)
                    .Select(person => new PlacementMove(person.Id, person.UnitId, person.SectorId))
                    .ToArray();
                if (moved.Length == 0) return Result<PlacementTrainings>.Success(new PlacementTrainings(0, 0, []));

                movedIds = [.. moved.Select(move => move.ParticipantId)];
                await store.PlaceAsync(tenant, movedIds, isUnit ? PlacementField.Unit : PlacementField.Sector, command.ValueId, token);
                return Result<PlacementTrainings>.Success(await placement.FollowAsync(tenant, moved, token));
            },
            _ => moved.Length == 0
                ? []
                : [lines.Accounts(tenant, UserAuditActions.PlacementChanged, $"{(isUnit ? UnitField : SectorField)}:{moved.Length}")],
            cancellationToken);
        if (!placed.IsSuccess) return Result<PlacementResult>.Failure(placed.Error);
        if (moved.Length == 0) return Result<PlacementResult>.Success(new PlacementResult(0, 0, 0, []));
        var trainings = placed.Value;

        return Result<PlacementResult>.Success(new PlacementResult(
            moved.Length,
            trainings.Added,
            trainings.Removed,
            trainings.ReceivedTrainings,
            isUnit ? await placement.CoordinatingElsewhereAsync(tenant, movedIds, cancellationToken) : []));
    }

    private Task<DomainError?> PlaceRefusalAsync(TenantId tenant, CompanyReach reach, bool isUnit, Guid? valueId, CancellationToken cancellationToken) =>
        isUnit
            ? placement.UnitRefusalAsync(tenant, reach, valueId, cancellationToken)
            : placement.SectorRefusalAsync(tenant, reach, unitId: null, valueId, cancellationToken);
}
