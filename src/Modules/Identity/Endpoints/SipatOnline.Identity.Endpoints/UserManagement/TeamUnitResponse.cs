using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Endpoints.UserManagement;

/// <summary>A unit, how many people with access it has, and who coordinates it.</summary>
public sealed record TeamUnitResponse(Guid Id, string Name, bool IsActive, int People, IReadOnlyList<TeamMemberResponse> Coordinators)
{
    public static TeamUnitResponse Of(TeamUnit unit) =>
        new(unit.Id, unit.Name, unit.IsActive, unit.People, [.. unit.Coordinators.Select(TeamMemberResponse.Of)]);
}
