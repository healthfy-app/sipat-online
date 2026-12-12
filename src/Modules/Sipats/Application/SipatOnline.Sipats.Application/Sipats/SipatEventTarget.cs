namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>One group a training is for: a unit, narrowed or not to one of its sectors, or (no unit) a sector in every unit.</summary>
public sealed record SipatEventTarget(Guid? UnitId, Guid? SectorId);
