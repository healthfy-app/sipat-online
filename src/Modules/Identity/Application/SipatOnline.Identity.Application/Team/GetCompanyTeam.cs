using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Team;

/// <summary>The whole team, for whoever administrates the company.</summary>
public sealed class GetCompanyTeam(CompanyPeopleAccess people, ICompanyTeamQueries queries) : IUseCase<GetCompanyTeamQuery, CompanyTeamView>
{
    public async Task<Result<CompanyTeamView>> HandleAsync(GetCompanyTeamQuery request, CancellationToken cancellationToken)
    {
        var manager = await people.AdministratorAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var team = await queries.TeamAsync(manager.Value.Tenant, cancellationToken);
        return Result<CompanyTeamView>.Success(new CompanyTeamView(team, manager.Value.Reach.Appoints));
    }
}
