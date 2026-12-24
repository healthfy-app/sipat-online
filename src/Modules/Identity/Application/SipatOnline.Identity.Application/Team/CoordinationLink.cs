namespace SipatOnline.Identity.Application.Team;

/// <summary>Someone, and one unit they coordinate.</summary>
public readonly record struct CoordinationLink(Guid UserId, Guid UnitId);
