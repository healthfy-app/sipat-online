using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>
/// The desk of the signup: the links of the company and who waits by each. A coordinator has the ones of their units;
/// the HR list, how many people the company has and the door of the login page are of who administers all of it.
/// </summary>
public sealed class GetSignupDesk(CompanyPeopleAccess people, ISignupDeskQueries desk, SignupLinkViews views, TimeProvider clock) : IUseCase<GetSignupDeskQuery, SignupDesk>
{
    public async Task<Result<SignupDesk>> HandleAsync(GetSignupDeskQuery query, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<SignupDesk>.Failure(manager.Error);
        var (tenant, reach, _) = manager.Value;
        var company = await desk.CompanyAsync(tenant, cancellationToken);
        var links = await desk.LinksAsync(tenant, cancellationToken);
        if (!reach.WholeCompany)
        {
            var own = links.Where(link => SignupLinkReach.IsTheirs(reach, link)).ToArray();
            var asking = await desk.WaitingByLinkAsync(tenant, reach.Narrow(PeopleScope.Everyone), cancellationToken);
            return Result<SignupDesk>.Success(new SignupDesk(company.Key, company.Name, company.LogoReference, company.PrimaryColor,
                own.Select(link => views.Link(link, asking.Where(item => item.LinkId == link.Id).Sum(item => item.Count))).ToArray(),
                asking.Sum(item => item.Count), 0, 0, 0, null, null));
        }

        var door = await desk.DoorAsync(tenant, clock.GetUtcNow(), cancellationToken);
        var waiting = await desk.WaitingByLinkAsync(tenant, PeopleScope.Everyone, cancellationToken);
        var byLink = waiting.Where(item => item.LinkId != null).ToDictionary(item => item.LinkId!.Value, item => item.Count);
        var roster = await desk.RosterCountAsync(tenant, cancellationToken);
        return Result<SignupDesk>.Success(new SignupDesk(company.Key, company.Name, company.LogoReference, company.PrimaryColor,
            links.Select(link => views.Link(link, byLink.GetValueOrDefault(link.Id))).ToArray(),
            waiting.Sum(item => item.Count), roster.Total, roster.Claimed,
            await desk.PeopleAsync(tenant, cancellationToken), company.MaxPeople,
            SignupLinkViews.Door(door, byLink.GetValueOrDefault(door.Id), company.MaxPeople)));
    }
}
