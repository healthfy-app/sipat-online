using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>A company of the calendar with every training it has.</summary>
public sealed record CalendarCompanyDetailResponse(CalendarCompanyResponse Company, IReadOnlyList<CalendarTrainingResponse> Trainings)
{
    public static CalendarCompanyDetailResponse Of(CalendarCompanyView view) =>
        new(CalendarCompanyResponse.Of(view.Company), [.. view.Trainings.Select(CalendarTrainingResponse.Of)]);
}
