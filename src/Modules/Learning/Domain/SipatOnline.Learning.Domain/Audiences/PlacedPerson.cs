namespace SipatOnline.Learning.Domain.Audiences;

/// <summary>An active person of the company and where they are: unit and sector, either one possibly missing.</summary>
public sealed record PlacedPerson(Guid Id, Guid? UnitId, Guid? SectorId);
