namespace SipatOnline.Identity.Application.Team;

/// <summary>The team, to whoever asks. <c>Appoints</c>: they choose the administrators.</summary>
public sealed record CompanyTeamView(CompanyTeam Team, bool Appoints);
