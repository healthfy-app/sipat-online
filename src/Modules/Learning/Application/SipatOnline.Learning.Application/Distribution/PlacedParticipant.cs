namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A person who takes trainings, and where the person is.</summary>
public sealed record PlacedParticipant(Guid Id, Guid? UnitId, Guid? SectorId);
