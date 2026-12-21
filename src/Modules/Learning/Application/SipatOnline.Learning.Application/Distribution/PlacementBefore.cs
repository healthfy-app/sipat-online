namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Where a person was before a change of unit or sector.</summary>
public sealed record PlacementBefore(Guid ParticipantId, Guid? UnitId, Guid? SectorId);
