namespace SipatOnline.Learning.Application.Draws;

/// <summary>Who won a prize, as the result shows them, with the address of their profile picture when they have one.</summary>
public sealed record DrawWinner(Guid PersonId, string Name, string? UnitName, string? SectorName, int DaysDone, int Prize, string? PrizeName, string? Picture = null);
