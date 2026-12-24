using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.People;

/// <summary>
/// The people of a company to whoever administrates some of it: who may be found, and what may be done about them. Who
/// is out of reach is not found; who is above is refused, with the reason.
/// </summary>
public sealed class CompanyPeopleAccess(UserAccess access, ICompanyPeopleStore store)
{
    /// <summary>Whoever administrates the company, or at least one unit of it.</summary>
    public async Task<Result<CompanyManager>> ManagerAsync(CancellationToken cancellationToken)
    {
        var reach = await access.ReachAsync(cancellationToken);
        if (!reach.Manages) return Result<CompanyManager>.Failure(IdentityErrors.CannotChangeUsers);
        var company = access.Company();
        return company.IsSuccess
            ? Result<CompanyManager>.Success(new CompanyManager(company.Value, reach, access.Me))
            : Result<CompanyManager>.Failure(company.Error);
    }

    /// <summary>The same, only of the whole company: its administrators and the operation.</summary>
    public async Task<Result<CompanyManager>> AdministratorAsync(CancellationToken cancellationToken)
    {
        var manager = await ManagerAsync(cancellationToken);
        return !manager.IsSuccess || manager.Value.Reach.WholeCompany
            ? manager
            : Result<CompanyManager>.Failure(IdentityErrors.CompanyAdministratorOnly);
    }

    /// <summary>Who chooses the administrators of a company: the operation.</summary>
    public async Task<Result<CompanyManager>> AppointerAsync(CancellationToken cancellationToken, bool adds = false)
    {
        var manager = await ManagerAsync(cancellationToken);
        // the partner's manager adds administrators to its companies, and takes none away
        return !manager.IsSuccess || manager.Value.Reach.Level == CompanyLevel.Operation || (adds && manager.Value.Reach.ForPartner)
            ? manager
            : Result<CompanyManager>.Failure(IdentityErrors.OnlyOperationAppoints);
    }

    /// <summary>Someone of the company, when whoever asks may do what they need about them.</summary>
    public async Task<Result<PersonStanding>> FindAsync(Guid userId, AccountPower need, CancellationToken cancellationToken)
    {
        var manager = await ManagerAsync(cancellationToken);
        return manager.IsSuccess ? await FindAsync(manager.Value, userId, need, cancellationToken) : manager.Error;
    }

    /// <summary>The same, by whoever was already found to administrate the company.</summary>
    public async Task<Result<PersonStanding>> FindAsync(CompanyManager manager, Guid userId, AccountPower need, CancellationToken cancellationToken)
    {
        var (tenant, reach, me) = manager;
        var person = await store.FindAsync(tenant, userId, cancellationToken);
        if (person is null) return Result<PersonStanding>.Failure(IdentityErrors.CollaboratorNotFound);
        var power = reach.Over(person.Level, person.UnitId, me == userId);
        return power >= need ? Result<PersonStanding>.Success(person)
            : power == AccountPower.None ? Result<PersonStanding>.Failure(IdentityErrors.CollaboratorNotFound)
            : Result<PersonStanding>.Failure(IdentityErrors.Refusal(reach, person.Level, me == userId));
    }
}
