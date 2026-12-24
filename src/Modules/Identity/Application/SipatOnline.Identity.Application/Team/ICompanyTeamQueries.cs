using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Team;

/// <summary>The team of a company as the page shows it: the administrators, each unit with its coordinators, and what was given and taken.</summary>
public interface ICompanyTeamQueries
{
    Task<CompanyTeam> TeamAsync(TenantId tenantId, CancellationToken cancellationToken);
}
