namespace SipatOnline.Learning.Application.Draws;

/// <summary>An active person of the company, where they are and their name, for the urn and the result; <paramref name="Picture"/>,
/// the address of their profile picture, when they have one.</summary>
public sealed record DrawPerson(Guid PersonId, string Name, Guid? UnitId, string? UnitName, string? SectorName, string? Picture = null);
