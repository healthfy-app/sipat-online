namespace SipatOnline.Identity.Application.Team;

/// <summary>What someone coordinates, after it was changed.</summary>
public sealed record Coordination(Guid UserId, IReadOnlyList<CoordinatedUnit> Units);
