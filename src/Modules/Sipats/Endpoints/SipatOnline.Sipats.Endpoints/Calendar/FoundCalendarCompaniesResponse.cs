using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>The first companies a search of the calendar found, and how many it found in all.</summary>
public sealed record FoundCalendarCompaniesResponse(IReadOnlyList<CalendarCompanyResponse> Companies, int Total)
{
    public static FoundCalendarCompaniesResponse Of(FoundCalendarCompanies found) => new([.. found.Companies.Select(CalendarCompanyResponse.Of)], found.Total);
}
