namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>A day of the calendar: the trainings held on it, and the ones of other companies that are only open on it.</summary>
/// <param name="OnlyOpen">The trainings people can still take on the day, of the companies with none held on it.</param>
public sealed record DayInTraining(IReadOnlyList<CalendarTraining> Held, IReadOnlyList<CalendarTraining> OnlyOpen)
{
    public static DayInTraining Of(DateOnly day, IReadOnlyList<CalendarTraining> trainings)
    {
        var held = trainings.Where(training => training.When.Held.Contains(day)).ToList();
        var busy = held.Select(training => training.CompanyId).ToHashSet();
        return new DayInTraining(held, [.. trainings.Where(training => training.IsOpenOn(day) && !busy.Contains(training.CompanyId))]);
    }
}
