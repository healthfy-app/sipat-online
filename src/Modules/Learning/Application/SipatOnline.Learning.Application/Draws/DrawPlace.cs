namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// How a participant is in a draw: the days of the training they finished, of the ones that count for it, whether they are
/// in the urn and with how many chances.
/// </summary>
public sealed record DrawPlace(int DaysDone, int DaysTotal, bool InUrn, int Chances);
