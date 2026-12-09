namespace SipatOnline.Identity.Application.Team;

/// <summary>Who takes care of the company and of each unit of it. <c>Appoints</c>: whoever asks chooses the administrators.</summary>
public sealed record CompanyTeam(IReadOnlyList<TeamMember> Administrators, IReadOnlyList<TeamUnit> Units, IReadOnlyList<TeamEvent> History, bool Appoints);
