namespace SipatOnline.Learning.Application.Audiences;

/// <summary>Where an active person of the company is: unit and sector, either one possibly missing.</summary>
public sealed record PlacedPerson(Guid? UnitId, Guid? SectorId);
