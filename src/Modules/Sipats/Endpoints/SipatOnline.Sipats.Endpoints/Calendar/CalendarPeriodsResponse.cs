using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>
/// A month of the calendar by company: today in Brasília, the month it is of, a page of its companies and how many it
/// has in all.
/// </summary>
public sealed record CalendarPeriodsResponse(
    DateOnly Today,
    DateOnly From,
    DateOnly To,
    int Total,
    int Offset,
    int Limit,
    IReadOnlyList<CalendarPeriodResponse> Companies)
{
    public static CalendarPeriodsResponse Of(CalendarPeriodsView view) => new(
        view.Today,
        view.Span.From,
        view.Span.To,
        view.Lines.TotalCount,
        view.Lines.Offset,
        view.Lines.Limit,
        [.. view.Lines.Items.Select(CalendarPeriodResponse.Of)]);
}
