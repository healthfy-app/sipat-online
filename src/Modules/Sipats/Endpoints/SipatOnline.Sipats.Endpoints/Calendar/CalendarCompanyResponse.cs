using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>A company on the calendar: its name, its colour and logo, and its last open day when it has a term.</summary>
public sealed record CalendarCompanyResponse(Guid Id, string Name, string Color, string? LogoReference, bool IsDemo, DateOnly? OpenUntil)
{
    public static CalendarCompanyResponse Of(CalendarCompanyRow company) =>
        new(company.Id, company.Name, company.Color, company.LogoReference, company.IsDemo, company.AccessUntil);
}
