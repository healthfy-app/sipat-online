namespace SipatOnline.Learning.Application.Draws;

/// <summary>An active person of the company, where they are and their name, for the urn and the result.</summary>
public sealed record DrawPerson(Guid PersonId, string Name, Guid? UnitId, string? UnitName, string? SectorName);
