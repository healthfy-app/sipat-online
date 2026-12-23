namespace SipatOnline.Learning.Contracts;

/// <summary>Where a person was before a change of unit or sector.</summary>
public sealed record PlaceBefore(Guid PersonId, Guid? UnitId, Guid? SectorId);
