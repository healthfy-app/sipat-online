using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>
/// Takes people out of the company: they lose the access, leave the lists and give their place back. Nothing is erased
/// (progress, certificates and what they wrote stay) and the access can be given back. Who cannot be taken out comes
/// back with the reason; who is out of reach is not even said to exist.
/// </summary>
public sealed class DeleteUsers(
    CompanyPeopleAccess people,
    ICompanyPeopleStore peopleStore,
    IAdministrationGuard guard,
    AccountAccess access,
    AuditedChange audited,
    AuditLines lines) : IUseCase<DeleteUsersCommand, DeletedAccounts>
{
    public const int MaximumDeletion = 5_000;

    public async Task<Result<DeletedAccounts>> HandleAsync(DeleteUsersCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var asked = (command.UserIds ?? []).Distinct().ToArray();
        if (asked.Length is 0 or > MaximumDeletion) return IdentityErrors.DeletionSize;

        var takenOut = await audited.RunAsync(
            token => TakeOutAsync(manager.Value, asked, token),
            result => lines.Access(manager.Value.Tenant, UserAuditActions.Deleted, result.Access),
            cancellationToken);
        return takenOut.Map(result => new DeletedAccounts(result.Access.Changed.Count, result.Kept));
    }

    private async Task<Result<TakenOut>> TakeOutAsync(CompanyManager manager, Guid[] asked, CancellationToken cancellationToken)
    {
        var (tenant, reach, me) = manager;
        // held before the levels are read: nobody starts or stops administrating between being judged and leaving
        await guard.LockCompanyAsync(tenant, cancellationToken);
        var kept = new List<KeptAccount>();
        var going = new List<Guid>();
        foreach (var person in await peopleStore.FindManyAsync(tenant, asked, cancellationToken))
        {
            var power = reach.Over(person.Level, person.UnitId, person.Id == me);
            if (power == AccountPower.Account) going.Add(person.Id);
            else if (power != AccountPower.None) kept.Add(new KeptAccount(person.Id, person.Name, Reason(person, me)));
        }

        if (going.Count == 0) return Result<TakenOut>.Success(new TakenOut(AccessChange.None, kept));
        return (await access.DeactivateAsync(tenant, going, cancellationToken)).Map(change => new TakenOut(change, kept));
    }

    private static string Reason(PersonStanding person, Guid? me) =>
        person.Id == me ? IdentityErrors.KeptOwnAccount
        : person.Level == CompanyLevel.Administrator ? IdentityErrors.KeptAdministrator
        : IdentityErrors.KeptCoordinator;

    private sealed record TakenOut(AccessChange Access, IReadOnlyList<KeptAccount> Kept);
}
