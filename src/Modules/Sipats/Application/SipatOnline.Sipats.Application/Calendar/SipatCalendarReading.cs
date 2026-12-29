using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>What every question about the calendar starts from: the trainings that are on it in some months.</summary>
public static class SipatCalendarReading
{
    /// <summary>The trainings of the months, as they are shown, and what was read for them.</summary>
    public static async Task<(IReadOnlyList<CalendarTraining> Trainings, SipatCalendarRows Rows)> ReadShownAsync(
        this ISipatCalendarQueries calendar, CalendarSpan span, CalendarChoice choice, CancellationToken cancellationToken)
    {
        var rows = await calendar.ReadAsync(span, cancellationToken);
        var trainings =
            from training in rows.Trainings
            join company in rows.Companies on training.CompanyId equals company.Id
            let shown = training.OnCalendar()
            where choice.Shows(shown.IsOut, company.IsDemo)
            select shown;
        var terms = rows.Companies.Where(company => company.AccessUntil is not null).ToDictionary(company => company.Id, company => company.AccessUntil!.Value);
        return (SipatCalendar.Of(span, trainings, terms), rows);
    }

    /// <summary>The companies some trainings are of, by name.</summary>
    public static IReadOnlyList<CalendarCompanyRow> CompaniesOf(this SipatCalendarRows rows, IEnumerable<CalendarTraining> trainings)
    {
        var owners = trainings.Select(training => training.CompanyId).ToHashSet();
        return [.. rows.Companies.Where(company => owners.Contains(company.Id))];
    }
}
