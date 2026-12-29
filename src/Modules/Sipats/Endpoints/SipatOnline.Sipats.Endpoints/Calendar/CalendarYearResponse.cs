using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>A year of the calendar in numbers: how many companies are in training in each month and on each day that has some.</summary>
public sealed record CalendarYearResponse(
    DateOnly Today,
    int Year,
    int Companies,
    int Trainings,
    bool HasDemos,
    IReadOnlyList<int> Months,
    IReadOnlyList<CalendarDayCountResponse> Days)
{
    public static CalendarYearResponse Of(CalendarYearView year) => new(
        year.Today,
        year.Year,
        year.Counts.Companies,
        year.Counts.Trainings,
        year.HasDemos,
        [.. year.Counts.Months.Select(month => month.Companies)],
        [.. year.Counts.Days.Select(CalendarDayCountResponse.Of)]);
}
