using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>
/// The HR list: the people who are in at once when they sign up, without waiting for anyone. It is the company's word
/// about who works there, so its spelling of the name, its unit and its sector are the ones that count.
/// </summary>
public sealed class ListSignupRoster(CompanyPeopleAccess people, ISignupRosterStore store) : IUseCase<ListSignupRosterQuery, SignupRosterPage>
{
    public const int PageSize = 100;

    public async Task<Result<SignupRosterPage>> HandleAsync(ListSignupRosterQuery query, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        return administrator.IsSuccess
            ? Result<SignupRosterPage>.Success(await store.PageAsync(administrator.Value.Tenant.Value, query.Search, query.MissingOnly, query.Offset, PageSize, cancellationToken))
            : Result<SignupRosterPage>.Failure(administrator.Error);
    }
}
