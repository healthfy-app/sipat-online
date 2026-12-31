namespace SipatOnline.Learning.Domain.Draws;

/// <summary>Someone the training was given to, with the days of it they finished.</summary>
public sealed record DrawCandidate(DrawPerson Person, int DaysDone, int DaysTotal)
{
    public DrawDays Days => new(DaysDone, DaysTotal);

    /// <summary>Their place in an urn of this rule, with their chances; none when the rule leaves them out.</summary>
    public DrawEntry? EntryBy(DrawRule rule, DrawChances chances) =>
        Days.Meet(rule) ? new DrawEntry(Person.PersonId, Person.UnitId, DaysDone, Days.Chances(chances)) : null;
}
