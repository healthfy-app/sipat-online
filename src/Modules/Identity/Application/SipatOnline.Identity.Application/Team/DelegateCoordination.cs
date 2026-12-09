using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Team;

/// <summary>Gives units to many at once, on top of what each already coordinates. Who cannot is left out, with the reason.</summary>
public sealed class DelegateCoordination(
    CompanyPeopleAccess people,
    ICompanyPeopleStore peopleStore,
    ICoordinationStore store,
    UserJournal journal) : IUseCase<DelegationRequest, Delegation>
{
    public const int MaximumPeople = 2000;

    public async Task<Result<Delegation>> HandleAsync(DelegationRequest request, CancellationToken cancellationToken)
    {
        var manager = await people.AdministratorAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<Delegation>.Failure(manager.Error);
        var tenant = manager.Value.Tenant;
        var ids = (request.UserIds ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > MaximumPeople) return Result<Delegation>.Failure(IdentityErrors.DelegationSize);
        var active = await store.ActiveUnitsAsync(tenant, cancellationToken);
        var wanted = request.Own ? [] : (request.UnitIds ?? []).Distinct().ToArray();
        if (!request.Own && (wanted.Length == 0 || !wanted.All(active.Contains)))
            return Result<Delegation>.Failure(IdentityErrors.UnitsRequired);

        var found = await peopleStore.FindManyAsync(tenant, ids, cancellationToken);
        var known = await store.LinksAsync(tenant, ids, cancellationToken);
        var kept = new List<KeptAccount>();
        var delegated = 0;
        foreach (var person in found)
        {
            if (Reason(person, request.Own, active) is { } reason)
            {
                kept.Add(new KeptAccount(person.Id, person.Name, reason));
                continue;
            }

            delegated++;
            foreach (var unit in (request.Own ? [person.UnitId!.Value] : wanted).Where(unit => !known.Contains((person.Id, unit))))
            {
                store.Give(tenant, person.Id, unit, manager.Value.User);
                await journal.WriteCoordinationAsync(UserAuditActions.CoordinationGiven, tenant, person.Id, unit, cancellationToken);
            }
        }

        await store.SaveAsync(cancellationToken);
        return Result<Delegation>.Success(new Delegation(delegated, kept));
    }

    /// <summary>Why someone is left out, or null.</summary>
    private static string? Reason(PersonStanding person, bool own, IReadOnlySet<Guid> active) =>
        person.Level == CompanyLevel.Administrator ? IdentityErrors.KeptWholeCompany
            : !person.IsActive ? IdentityErrors.KeptWithoutAccess
            : own && (person.UnitId is not { } unit || !active.Contains(unit)) ? IdentityErrors.KeptWithoutUnit
            : null;
}
