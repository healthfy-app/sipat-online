namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>
/// A calendar in numbers: how many companies have a training held on each day and in each month. A company counts once,
/// however many trainings it has there, so the numbers say how many companies there are to look after.
/// </summary>
/// <param name="Days">The days with some company, in order; the others have none.</param>
/// <param name="Months">Every month of the span, also the ones with no company.</param>
/// <param name="Companies">The companies with a training held in the span.</param>
/// <param name="Trainings">The trainings held in the span.</param>
public sealed record CalendarCounts(IReadOnlyList<DayCount> Days, IReadOnlyList<MonthCount> Months, int Companies, int Trainings)
{
    public static CalendarCounts Of(CalendarSpan span, IEnumerable<CalendarTraining> trainings)
    {
        var held = trainings
            .SelectMany(training => training.When.Held
                .Where(day => span.Touches(day, day))
                .Select(day => (Day: day, training.CompanyId, training.Id)))
            .ToList();
        var months = held.ToLookup(item => new DateOnly(item.Day.Year, item.Day.Month, 1), item => item.CompanyId);

        return new CalendarCounts(
            [.. held.GroupBy(item => item.Day, item => item.CompanyId).OrderBy(day => day.Key).Select(day => new DayCount(day.Key, day.Distinct().Count()))],
            [.. Enumerable.Range(0, span.Months).Select(span.From.AddMonths).Select(month => new MonthCount(month, months[month].Distinct().Count()))],
            held.Select(item => item.CompanyId).Distinct().Count(),
            held.Select(item => item.Id).Distinct().Count());
    }
}
