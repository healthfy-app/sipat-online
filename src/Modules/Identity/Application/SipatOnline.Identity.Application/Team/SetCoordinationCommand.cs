namespace SipatOnline.Identity.Application.Team;

/// <summary>The units someone coordinates, in place of the ones they had; none takes the coordination from them.</summary>
public sealed record SetCoordinationCommand(Guid UserId, IReadOnlyList<Guid>? UnitIds);
