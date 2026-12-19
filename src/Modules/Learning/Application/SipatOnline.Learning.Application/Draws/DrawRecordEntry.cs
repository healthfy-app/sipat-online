namespace SipatOnline.Learning.Application.Draws;

/// <summary>Someone in the urn as the record lists them: who, where, the days they did and their chances.</summary>
public sealed record DrawRecordEntry(string Name, string? UnitName, string? SectorName, int DaysDone, int Chances);
