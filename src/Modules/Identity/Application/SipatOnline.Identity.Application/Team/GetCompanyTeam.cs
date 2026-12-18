using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Team;

/// <summary>The whole team, for whoever administrates the company.</summary>
public sealed class GetCompanyTeam(CompanyPeopleAccess people, ICompanyTeamQueries queries) : IUseCase<GetCompanyTeamQuery, CompanyTeam>
{
    public async Task<Result<CompanyTeam>> HandleAsync(GetCompanyTeamQuery request, CancellationToken cancellationToken)
    {
        var manager = await people.AdministratorAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<CompanyTeam>.Failure(manager.Error);
        var team = await queries.TeamAsync(manager.Value.Tenant, cancellationToken);
        return Result<CompanyTeam>.Success(team with { Appoints = manager.Value.Reach.Level == CompanyLevel.Operation || manager.Value.Reach.ForPartner });
    }
}
