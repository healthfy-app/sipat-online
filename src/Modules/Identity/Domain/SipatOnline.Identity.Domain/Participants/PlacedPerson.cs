using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Participants;

/// <summary>Someone a placement may move: their level, and the unit and sector they are in now.</summary>
public sealed record PlacedPerson(Guid Id, CompanyLevel Level, Guid? UnitId, Guid? SectorId);
