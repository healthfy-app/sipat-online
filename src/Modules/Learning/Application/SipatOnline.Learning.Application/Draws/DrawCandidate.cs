namespace SipatOnline.Learning.Application.Draws;

/// <summary>Someone the training was given to, with the days of it they finished.</summary>
public sealed record DrawCandidate(DrawPerson Person, int DaysDone, int DaysTotal);
