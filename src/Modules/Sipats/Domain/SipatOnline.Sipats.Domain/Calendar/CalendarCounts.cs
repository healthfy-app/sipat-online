namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>
/// A calendar in numbers: how many companies have a training held on each day and in each month, and how many are on it
/// in all. A company counts once, however many trainings it has there, so the numbers say how many companies there are
/// to look after.
/// </summary>
/// <param name="Days">The days with some company in training, in order; the others have none.</param>
/// <param name="Months">Every month of the span, also the ones with no company in training.</param>
/// <param name="Companies">The companies on the calendar in the span: in training in it, or only still open.</param>
/// <param name="Trainings">The trainings they have on it.</param>
public sealed record CalendarCounts(IReadOnlyList<DayCount> Days, IReadOnlyList<MonthCount> Months, int Companies, int Trainings)
{
    /// <param name="span">The months to count.</param>
    /// <param name="trainings">The trainings, with the day its company closes on the one that carries it (see <see cref="SipatCalendar.Of"/>).</param>
    public static CalendarCounts Of(CalendarSpan span, IEnumerable<CalendarTraining> trainings)
    {
        var all = trainings.Where(training => span.Touches(training.When.First, training.Until)).ToList();
        var held = all
            .SelectMany(training => training.When.Held
                .Where(day => span.Touches(day, day))
                .Select(day => (Day: day, training.CompanyId)))
            .ToList();
        var months = held.ToLookup(item => new DateOnly(item.Day.Year, item.Day.Month, 1), item => item.CompanyId);

        return new CalendarCounts(
            [.. held.GroupBy(item => item.Day, item => item.CompanyId).OrderBy(day => day.Key).Select(day => new DayCount(day.Key, day.Distinct().Count()))],
            [.. Enumerable.Range(0, span.Months).Select(span.From.AddMonths).Select(month => new MonthCount(month, months[month].Distinct().Count()))],
            all.Select(training => training.CompanyId).Distinct().Count(),
            all.Count);
    }
}
