namespace SipatOnline.Learning.Application.Draws;

/// <summary>Someone in the urn, as it was when the draw started: their unit, the days they had finished and their chances.</summary>
public sealed record DrawEntry(Guid PersonId, Guid? UnitId, int DaysDone, int Chances);
