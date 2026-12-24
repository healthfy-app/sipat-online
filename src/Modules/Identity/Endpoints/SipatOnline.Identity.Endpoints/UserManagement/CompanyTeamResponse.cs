using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Endpoints.UserManagement;

/// <summary>Who takes care of the company and of each unit of it, with the addresses of their pictures.</summary>
public sealed record CompanyTeamResponse(
    IReadOnlyList<TeamMemberResponse> Administrators,
    IReadOnlyList<TeamUnitResponse> Units,
    IReadOnlyList<TeamEvent> History,
    bool Appoints)
{
    public static CompanyTeamResponse Of(CompanyTeam team) => new(
        [.. team.Administrators.Select(TeamMemberResponse.Of)], [.. team.Units.Select(TeamUnitResponse.Of)], team.History, team.Appoints);
}
