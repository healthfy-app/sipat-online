namespace SipatOnline.Identity.Application.Team;

/// <summary>A unit, how many people with access it has, and who coordinates it.</summary>
public sealed record TeamUnit(Guid Id, string Name, bool IsActive, int People, IReadOnlyList<TeamMember> Coordinators);
