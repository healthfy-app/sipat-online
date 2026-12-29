namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>A day of the calendar: the trainings held on it, and how many other companies only have one open.</summary>
/// <param name="OnlyOpen">The companies with a training people can still take on the day, and none held on it.</param>
public sealed record DayInTraining(IReadOnlyList<CalendarTraining> Held, int OnlyOpen)
{
    public static DayInTraining Of(DateOnly day, IReadOnlyList<CalendarTraining> trainings)
    {
        var held = trainings.Where(training => training.When.Held.Contains(day)).ToList();
        var open = trainings.Where(training => training.IsOpenOn(day)).Select(training => training.CompanyId);
        return new DayInTraining(held, open.Except(held.Select(training => training.CompanyId)).Count());
    }
}
