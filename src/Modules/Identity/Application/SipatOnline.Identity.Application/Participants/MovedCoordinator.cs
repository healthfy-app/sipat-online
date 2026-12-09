using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>Someone who changed unit and coordinates some: the coordination does not change by itself, and the screen asks.</summary>
public sealed record MovedCoordinator(Guid Id, string Name, Guid? UnitId, string? UnitName, IReadOnlyList<CoordinatedUnit> Coordinates);
