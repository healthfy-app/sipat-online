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
    ICompanyAccountStore accounts,
    UserJournal journal) : IUseCase<DeleteUsersCommand, DeletedAccounts>
{
    public const int MaximumDeletion = 5_000;

    public async Task<Result<DeletedAccounts>> HandleAsync(DeleteUsersCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DeletedAccounts>.Failure(manager.Error);
        var (tenant, reach, me) = manager.Value;
        var asked = (command.UserIds ?? []).Distinct().ToArray();
        if (asked.Length is 0 or > MaximumDeletion) return Result<DeletedAccounts>.Failure(IdentityErrors.DeletionSize);

        await using var transaction = await journal.BeginAsync(cancellationToken);
        await peopleStore.LockCompanyAsync(tenant, cancellationToken);
        var kept = new List<KeptAccount>();
        var going = new List<PersonStanding>();
        foreach (var person in await peopleStore.FindManyAsync(tenant, asked, cancellationToken))
        {
            var power = reach.Over(person.Level, person.UnitId, person.Id == me);
            if (power == AccountPower.Account) going.Add(person);
            else if (power != AccountPower.None) kept.Add(new KeptAccount(person.Id, person.Name, Reason(person, me)));
        }
        if (going.Count == 0) return Result<DeletedAccounts>.Success(new DeletedAccounts(0, kept));

        var administrators = going.Where(person => person.Level == CompanyLevel.Administrator).Select(person => person.Id).ToArray();
        if (administrators.Length > 0 && !await peopleStore.OthersAdministerAsync(tenant, administrators, cancellationToken))
            return Result<DeletedAccounts>.Failure(IdentityErrors.LastAdministrator);
        var deactivated = await accounts.DeactivateAsync(tenant, going.Select(person => person.Id).ToArray(), cancellationToken);
        foreach (var userId in deactivated) await journal.WriteAsync(UserAuditActions.Deleted, userId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<DeletedAccounts>.Success(new DeletedAccounts(deactivated.Count, kept));
    }

    private static string Reason(PersonStanding person, Guid? me) =>
        person.Id == me ? IdentityErrors.KeptOwnAccount
        : person.Level == CompanyLevel.Administrator ? IdentityErrors.KeptAdministrator
        : IdentityErrors.KeptCoordinator;
}
