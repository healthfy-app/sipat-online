using SipatOnline.Sipats.Domain.Calendar;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// The operation's calendar for some months: the trainings on it, in the order they start, and their companies, by name.
/// </summary>
/// <param name="Today">Brasília's: the page never does the calendar itself.</param>
public sealed record SipatCalendarView(DateOnly Today, CalendarSpan Span, IReadOnlyList<CalendarCompanyRow> Companies, IReadOnlyList<CalendarTraining> Trainings)
{
    /// <summary>What was read, as the calendar shows it. A company none of whose trainings is shown is left out.</summary>
    public static SipatCalendarView Of(DateOnly today, CalendarSpan span, SipatCalendarRows rows)
    {
        var terms = rows.Companies
            .Where(company => company.AccessUntil is not null)
            .ToDictionary(company => company.Id, company => company.AccessUntil!.Value);
        var trainings = SipatCalendar.Of(span, rows.Trainings.Select(OnCalendar), terms);
        var shown = trainings.Select(training => training.CompanyId).ToHashSet();

        return new SipatCalendarView(today, span, [.. rows.Companies.Where(company => shown.Contains(company.Id))], trainings);
    }

    private static CalendarTraining OnCalendar(CalendarTrainingRow row) => new(
        row.Id,
        row.CompanyId,
        row.Title,
        row.Status == SipatEventStatus.Published,
        TrainingStretch.Of(row.StartsAt, row.EndsAt, row.Days));
}
