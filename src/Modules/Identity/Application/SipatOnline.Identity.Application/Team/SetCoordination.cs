using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Team;

/// <summary>Replaces the units someone coordinates. Every unit given or taken is written down, by whom and when.</summary>
public sealed class SetCoordination(
    CompanyPeopleAccess people,
    ICompanyPeopleStore peopleStore,
    ICoordinationStore store,
    AuditedChange audited,
    AuditLines lines) : IUseCase<SetCoordinationCommand, Coordination>
{
    public async Task<Result<Coordination>> HandleAsync(SetCoordinationCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.AdministratorAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var tenant = manager.Value.Tenant;

        var changed = await audited.RunAsync(
            token => ReplaceAsync(manager.Value, command.UserId, (command.UnitIds ?? []).Distinct().ToArray(), token),
            change => [.. lines.Coordination(tenant, change.Given, change.Taken)],
            cancellationToken);
        if (!changed.IsSuccess) return changed.Error;
        return Result<Coordination>.Success(
            new Coordination(command.UserId, await store.UnitsOfAsync(tenant, command.UserId, cancellationToken)));
    }

    private async Task<Result<Change>> ReplaceAsync(CompanyManager manager, Guid userId, Guid[] wanted, CancellationToken cancellationToken)
    {
        var tenant = manager.Tenant;
        await peopleStore.LockCompanyAsync(tenant, cancellationToken);
        var person = await people.FindAsync(userId, AccountPower.See, cancellationToken);
        if (!person.IsSuccess) return person.Error;

        var current = await store.LinksAsync(tenant, [userId], cancellationToken);
        var asked = wanted.Select(unit => new CoordinationLink(userId, unit)).ToArray();
        var given = asked.Except(current).ToArray();
        if (given.Length > 0 && Refusal(person.Value) is { } refusal) return refusal;
        // one already coordinated stays even if the unit was put away since
        if (!(await store.ActiveUnitsAsync(tenant, cancellationToken)).IsSupersetOf(given.Select(link => link.UnitId)))
            return IdentityErrors.UnitNotListed;

        var taken = current.Except(asked).ToArray();
        await store.TakeAsync(tenant, taken, cancellationToken);
        store.Give(tenant, given, manager.User);
        // whoever has no unit left ends the sessions that still say they coordinate
        if (asked.Length == 0 && taken.Length > 0) await store.EndSessionsAsync(tenant, userId, cancellationToken);
        return Result<Change>.Success(new Change(given, taken));
    }

    /// <summary>Why someone cannot coordinate, or null.</summary>
    private static DomainError? Refusal(PersonStanding person) =>
        !person.IsActive ? IdentityErrors.CoordinatorInactive
            : person.Level == CompanyLevel.Administrator ? IdentityErrors.CoordinatorAdministrator
            : null;

    private sealed record Change(IReadOnlyCollection<CoordinationLink> Given, IReadOnlyCollection<CoordinationLink> Taken);
}
