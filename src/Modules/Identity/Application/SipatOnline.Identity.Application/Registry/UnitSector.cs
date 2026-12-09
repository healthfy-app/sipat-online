namespace SipatOnline.Identity.Application.Registry;

/// <summary>A sector that exists inside a unit, and how many people of that unit are in it.</summary>
public sealed record UnitSector(Guid UnitId, Guid SectorId, int PeopleCount);
