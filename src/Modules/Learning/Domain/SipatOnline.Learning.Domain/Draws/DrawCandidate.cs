namespace SipatOnline.Learning.Domain.Draws;

/// <summary>Someone the training was given to, with the days of it they finished.</summary>
public sealed record DrawCandidate(DrawPerson Person, int DaysDone, int DaysTotal)
{
    public DrawDays Days => new(DaysDone, DaysTotal);
}
