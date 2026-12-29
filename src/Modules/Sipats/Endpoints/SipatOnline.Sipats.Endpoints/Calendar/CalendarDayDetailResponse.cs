using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>Who is in training on a day, and how many other companies only have a training open on it.</summary>
public sealed record CalendarDayDetailResponse(
    DateOnly Day,
    IReadOnlyList<CalendarCompanyResponse> Companies,
    IReadOnlyList<CalendarTrainingResponse> Trainings,
    int OnlyOpen)
{
    public static CalendarDayDetailResponse Of(CalendarDayView day) =>
        new(day.Day, [.. day.Companies.Select(CalendarCompanyResponse.Of)], [.. day.InTraining.Held.Select(CalendarTrainingResponse.Of)], day.InTraining.OnlyOpen);
}
