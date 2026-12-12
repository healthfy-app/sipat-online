namespace SipatOnline.Identity.Application.Team;

/// <summary>Someone in the company's administration, or who coordinates a unit of it.</summary>
public sealed record TeamMember(Guid Id, string Name, string Login, bool IsActive, Guid? UnitId, string? UnitName, string? Picture);
