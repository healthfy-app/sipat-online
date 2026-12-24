namespace SipatOnline.Identity.Application.Team;

/// <summary>Who takes care of the company and of each unit of it, and the latest levels given and taken.</summary>
public sealed record CompanyTeam(IReadOnlyList<TeamMember> Administrators, IReadOnlyList<TeamUnit> Units, IReadOnlyList<TeamEvent> History);
