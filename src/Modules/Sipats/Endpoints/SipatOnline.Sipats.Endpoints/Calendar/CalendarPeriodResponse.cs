using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>
/// A company as a line of a month: the days of the month it has training on (<c>Held</c>) and the stretches it is on the
/// calendar for, whole, to the day it closes. <c>IsOut</c> is false while everything it has there is a draft.
/// </summary>
public sealed record CalendarPeriodResponse(
    CalendarCompanyResponse Company,
    int Trainings,
    bool IsOut,
    IReadOnlyList<DateOnly> Held,
    IReadOnlyList<CalendarStretchResponse> Stretches)
{
    public static CalendarPeriodResponse Of(CalendarPeriodLine line) => new(
        CalendarCompanyResponse.Of(line.Company),
        line.Period.Trainings,
        line.Period.IsOut,
        line.Period.Held,
        [.. line.Period.Stretches.Select(CalendarStretchResponse.Of)]);
}
