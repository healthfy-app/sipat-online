using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Team;

/// <summary>Gives units to many at once, on top of what each already coordinates. Who cannot is left out, with the reason.</summary>
public sealed class DelegateCoordination(
    CompanyPeopleAccess people,
    ICompanyPeopleStore peopleStore,
    IAdministrationGuard guard,
    ICoordinationStore store,
    AuditedChange audited,
    AuditLines lines) : IUseCase<DelegationRequest, Delegation>
{
    public const int MaximumPeople = 2000;

    public async Task<Result<Delegation>> HandleAsync(DelegationRequest request, CancellationToken cancellationToken)
    {
        var manager = await people.AdministratorAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var ids = (request.UserIds ?? []).Distinct().ToArray();
        if (ids.Length is 0 or > MaximumPeople) return IdentityErrors.DelegationSize;

        var delegated = await audited.RunAsync(
            token => GiveAsync(manager.Value, request, ids, token),
            result => [.. lines.Coordination(manager.Value.Tenant, result.Given, [])],
            cancellationToken);
        return delegated.Map(result => result.Answer);
    }

    private async Task<Result<Delegated>> GiveAsync(CompanyManager manager, DelegationRequest request, Guid[] ids, CancellationToken cancellationToken)
    {
        var tenant = manager.Tenant;
        await guard.LockCompanyAsync(tenant, cancellationToken);
        var active = await store.ActiveUnitsAsync(tenant, cancellationToken);
        var wanted = request.Own ? [] : (request.UnitIds ?? []).Distinct().ToArray();
        if (!request.Own && (wanted.Length == 0 || !wanted.All(active.Contains))) return IdentityErrors.UnitsRequired;

        var kept = new List<KeptAccount>();
        var links = new List<CoordinationLink>();
        var found = await peopleStore.FindManyAsync(tenant, ids, cancellationToken);
        foreach (var person in found)
        {
            if (Reason(person, request.Own, active) is { } reason) kept.Add(new KeptAccount(person.Id, person.Name, reason));
            else links.AddRange((request.Own ? [person.UnitId!.Value] : wanted).Select(unit => new CoordinationLink(person.Id, unit)));
        }

        var given = links.Except(await store.LinksAsync(tenant, ids, cancellationToken)).ToArray();
        store.Give(tenant, given, manager.User);
        return Result<Delegated>.Success(new Delegated(new Delegation(found.Count - kept.Count, kept), given));
    }

    /// <summary>Why someone is left out, or null.</summary>
    private static string? Reason(PersonStanding person, bool own, IReadOnlySet<Guid> active) =>
        person.Level == CompanyLevel.Administrator ? IdentityErrors.KeptWholeCompany
            : !person.IsActive ? IdentityErrors.KeptWithoutAccess
            : own && (person.UnitId is not { } unit || !active.Contains(unit)) ? IdentityErrors.KeptWithoutUnit
            : null;

    private sealed record Delegated(Delegation Answer, IReadOnlyCollection<CoordinationLink> Given);
}
