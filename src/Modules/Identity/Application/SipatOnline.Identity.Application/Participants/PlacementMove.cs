namespace SipatOnline.Identity.Application.Participants;

/// <summary>Where someone was before a change of unit or sector.</summary>
public sealed record PlacementMove(Guid ParticipantId, Guid? UnitId, Guid? SectorId);
