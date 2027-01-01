using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>
/// Who took the places of a link. It is of who administers the whole company: whoever came in by the link of a unit may be
/// of another one by now, and a coordinator sees only their own people.
/// </summary>
public sealed class ListSignupLinkPeople(CompanyPeopleAccess people, SignupLinkAccess access, ISignupLinkPeople places)
    : IUseCase<ListSignupLinkPeopleQuery, Page<SignupLinkPerson>>
{
    public async Task<Result<Page<SignupLinkPerson>>> HandleAsync(ListSignupLinkPeopleQuery query, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        if (!administrator.IsSuccess) return administrator.Error;
        var link = await access.FindAsync(administrator.Value, query.LinkId, cancellationToken);
        if (!link.IsSuccess) return link.Error;
        return Result<Page<SignupLinkPerson>>.Success(await places.OfLinkAsync(administrator.Value.Tenant, link.Value.Id, query.List, cancellationToken));
    }
}
