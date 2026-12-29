using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>
/// A company on the calendar: its name, its colour and logo, its last open day when it has a term, and how many companies
/// came before it.
/// </summary>
public sealed record CalendarCompanyResponse(Guid Id, string Name, string Color, string? LogoReference, bool IsDemo, DateOnly? OpenUntil, int Arrival)
{
    public static CalendarCompanyResponse Of(CalendarCompanyRow company) =>
        new(company.Id, company.Name, company.Color, company.LogoReference, company.IsDemo, company.AccessUntil, company.Arrival);
}
