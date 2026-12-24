namespace SipatOnline.Learning.Application.Draws.Live;

/// <summary>
/// The participant looking at a draw: their days of the training (up to the draw's day), whether they are in the urn and
/// with how many chances (while the draw waits: as it would be if it were drawn now), the prize they won, and their unit
/// when the draw is by unit.
/// </summary>
public sealed record DrawLiveMine(int DaysDone, int DaysTotal, bool InUrn, int Chances, int? Prize, string? PrizeName, string? UnitName);
