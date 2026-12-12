namespace SipatOnline.Identity.Endpoints.Participants;

/// <summary><c>Field</c> is "unit" or "sector"; a null <c>ValueId</c> takes the unit or sector off.</summary>
public sealed record ChangePlacementRequest(IReadOnlyList<Guid>? UserIds, string? Field, Guid? ValueId);
