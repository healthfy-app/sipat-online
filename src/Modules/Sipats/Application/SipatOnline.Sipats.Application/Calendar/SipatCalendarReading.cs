using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>What every question about the calendar starts from: the trainings that are on it in some months, or on some days.</summary>
public static class SipatCalendarReading
{
    /// <summary>The trainings of the months, as they are shown, and what was read for them.</summary>
    public static async Task<(IReadOnlyList<CalendarTraining> Trainings, SipatCalendarRows Rows)> ReadShownAsync(
        this ISipatCalendarQueries calendar, CalendarSpan span, CalendarChoice choice, CancellationToken cancellationToken)
    {
        var rows = await calendar.ReadAsync(span, cancellationToken);
        return (SipatCalendar.Of(span, Shown(rows, choice), rows.Terms()), rows);
    }

    /// <summary>The last open day of each company that has one.</summary>
    public static IReadOnlyDictionary<Guid, DateOnly> Terms(this SipatCalendarRows rows) =>
        rows.Companies.Where(company => company.AccessUntil is not null).ToDictionary(company => company.Id, company => company.AccessUntil!.Value);

    /// <summary>
    /// The trainings with a day of their own from <paramref name="first"/> to <paramref name="last"/>, as they are shown,
    /// and what was read for them. It is what counting the days and naming who is on one start from: fewer trainings are
    /// read than for the months, since a company that is only still open has none of its days there.
    /// </summary>
    public static async Task<(IReadOnlyList<CalendarTraining> Trainings, SipatCalendarRows Rows)> ReadHeldAsync(
        this ISipatCalendarQueries calendar, DateOnly first, DateOnly last, CalendarChoice choice, CancellationToken cancellationToken)
    {
        var rows = await calendar.ReadBetweenAsync(first, last, cancellationToken);
        return (SipatCalendar.Between(first, last, Shown(rows, choice)), rows);
    }

    /// <summary>The companies some trainings are of, by name.</summary>
    public static IReadOnlyList<CalendarCompanyRow> CompaniesOf(this SipatCalendarRows rows, IEnumerable<CalendarTraining> trainings)
    {
        var owners = trainings.Select(training => training.CompanyId).ToHashSet();
        return [.. rows.Companies.Where(company => owners.Contains(company.Id))];
    }

    /// <summary>What was read, as the calendar shows it: without the drafts and the demonstrations that were not asked for.</summary>
    private static IEnumerable<CalendarTraining> Shown(SipatCalendarRows rows, CalendarChoice choice) =>
        from training in rows.Trainings
        join company in rows.Companies on training.CompanyId equals company.Id
        let shown = training.OnCalendar()
        where choice.Shows(shown.IsOut, company.IsDemo)
        select shown;
}
