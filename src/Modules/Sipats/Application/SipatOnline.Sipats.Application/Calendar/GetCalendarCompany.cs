using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// One company alone on the calendar: all its trainings, of any year, and its drafts when the calendar shows drafts. A
/// company of demonstration is shown whatever the calendar hides: it was asked for by itself. The last training it has
/// carries the day the company closes, as in the months: alone, the company is there for as long as its line there is.
/// </summary>
public sealed class GetCalendarCompany(ICurrentActor actor, ITenantContext tenantContext, ISipatCalendarQueries calendar)
    : IUseCase<GetCalendarCompanyQuery, CalendarCompanyView>
{
    public async Task<Result<CalendarCompanyView>> HandleAsync(GetCalendarCompanyQuery query, CancellationToken cancellationToken)
    {
        // inside a company the filter would show only that company's: the calendar is of all of them, or of nobody
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return SipatCalendarErrors.Forbidden;

        var rows = await calendar.ReadCompanyAsync(query.CompanyId, cancellationToken);
        if (rows.Companies is not [var company]) return SipatCalendarErrors.CompanyNotFound;

        var shown = rows.Trainings
            .Select(training => training.OnCalendar())
            .Where(training => query.Choice.ShowsTraining(training.IsOut));
        return Result<CalendarCompanyView>.Success(new CalendarCompanyView(company, SipatCalendar.Whole(shown, rows.Terms())));
    }
}
