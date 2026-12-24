using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Endpoints.UserManagement;

/// <summary>Who takes care of the company and of each unit of it, with the addresses of their pictures.</summary>
public sealed record CompanyTeamResponse(
    IReadOnlyList<TeamMemberResponse> Administrators,
    IReadOnlyList<TeamUnitResponse> Units,
    IReadOnlyList<TeamEvent> History,
    bool Appoints)
{
    public static CompanyTeamResponse Of(CompanyTeamView view) => new(
        [.. view.Team.Administrators.Select(TeamMemberResponse.Of)], [.. view.Team.Units.Select(TeamUnitResponse.Of)], view.Team.History, view.Appoints);
}
