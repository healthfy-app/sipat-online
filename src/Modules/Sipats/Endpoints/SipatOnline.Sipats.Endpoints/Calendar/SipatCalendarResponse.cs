using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>The calendar as the page gets it: today in Brasília, the months it is of, the companies and their trainings.</summary>
public sealed record SipatCalendarResponse(
    DateOnly Today,
    DateOnly From,
    DateOnly To,
    IReadOnlyList<CalendarCompanyResponse> Companies,
    IReadOnlyList<CalendarTrainingResponse> Trainings)
{
    public static SipatCalendarResponse Of(SipatCalendarView calendar) => new(
        calendar.Today,
        calendar.Span.From,
        calendar.Span.To,
        [.. calendar.Companies.Select(CalendarCompanyResponse.Of)],
        [.. calendar.Trainings.Select(CalendarTrainingResponse.Of)]);
}
