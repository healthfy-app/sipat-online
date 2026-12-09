using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Team;

/// <summary>Replaces the units someone coordinates. Every unit given or taken is written down, by whom and when.</summary>
public sealed class SetCoordination(CompanyPeopleAccess people, ICoordinationStore store, UserJournal journal)
    : IUseCase<SetCoordinationCommand, Coordination>
{
    public async Task<Result<Coordination>> HandleAsync(SetCoordinationCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.AdministratorAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<Coordination>.Failure(manager.Error);
        var tenant = manager.Value.Tenant;
        var person = await people.FindAsync(command.UserId, AccountPower.See, cancellationToken);
        if (!person.IsSuccess) return Result<Coordination>.Failure(person.Error);
        var wanted = (command.UnitIds ?? []).Distinct().ToArray();
        var current = await store.CoordinatedAsync(tenant, command.UserId, cancellationToken);
        var added = wanted.Except(current).ToArray();
        if (added.Length > 0 && Refusal(person.Value) is { } refusal) return Result<Coordination>.Failure(refusal);
        // one already coordinated stays even if the unit was put away since
        if (!(await store.ActiveUnitsAsync(tenant, cancellationToken)).IsSupersetOf(added))
            return Result<Coordination>.Failure(IdentityErrors.UnitNotListed);

        var gone = current.Except(wanted).ToArray();
        await store.TakeAsync(tenant, command.UserId, gone, cancellationToken);
        foreach (var unit in added) store.Give(tenant, command.UserId, unit, manager.Value.User);
        foreach (var unit in added) await journal.WriteCoordinationAsync(UserAuditActions.CoordinationGiven, tenant, command.UserId, unit, cancellationToken);
        foreach (var unit in gone) await journal.WriteCoordinationAsync(UserAuditActions.CoordinationRemoved, tenant, command.UserId, unit, cancellationToken);
        // whoever has no unit left ends the sessions that still say they coordinate
        if (wanted.Length == 0 && current.Count > 0) await store.EndSessionsAsync(tenant, command.UserId, cancellationToken);
        await store.SaveAsync(cancellationToken);
        return Result<Coordination>.Success(
            new Coordination(command.UserId, await store.UnitsOfAsync(tenant, command.UserId, cancellationToken)));
    }

    /// <summary>Why someone cannot coordinate, or null.</summary>
    private static DomainError? Refusal(PersonStanding person) =>
        !person.IsActive ? IdentityErrors.CoordinatorInactive
            : person.Level == CompanyLevel.Administrator ? IdentityErrors.CoordinatorAdministrator
            : null;
}
