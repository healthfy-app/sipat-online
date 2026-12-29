using SipatOnline.Sipats.Application.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>A company on the calendar: its name, its logo, and its last open day when it has a term.</summary>
public sealed record CalendarCompanyResponse(Guid Id, string Name, string? LogoReference, bool IsDemo, DateOnly? OpenUntil)
{
    public static CalendarCompanyResponse Of(CalendarCompanyRow company) =>
        new(company.Id, company.Name, company.LogoReference, company.IsDemo, company.AccessUntil);
}
