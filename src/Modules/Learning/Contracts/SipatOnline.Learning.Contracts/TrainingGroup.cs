namespace SipatOnline.Learning.Contracts;

/// <summary>One group a training is for: a unit, a sector of it, or (without a unit) that sector in every unit.</summary>
public sealed record TrainingGroup(Guid? UnitId, Guid? SectorId);
