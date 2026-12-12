namespace SipatOnline.Identity.Application.Registry;

/// <summary>Someone who coordinates a unit.</summary>
public sealed record UnitCoordinatorName(Guid UnitId, Guid UserId, string Name);
