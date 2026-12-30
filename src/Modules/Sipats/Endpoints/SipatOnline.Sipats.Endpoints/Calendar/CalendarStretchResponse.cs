using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>Some days in a row of a company on the calendar, from the first to the last.</summary>
public sealed record CalendarStretchResponse(DateOnly First, DateOnly Last)
{
    public static CalendarStretchResponse Of(CalendarStretch stretch) => new(stretch.First, stretch.Last);
}
