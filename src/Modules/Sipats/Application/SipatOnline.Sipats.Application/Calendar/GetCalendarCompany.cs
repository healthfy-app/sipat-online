using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// One company alone on the calendar: all its trainings, of any year, and its drafts when the calendar shows drafts. A
/// company of demonstration is shown whatever the calendar hides: it was asked for by itself.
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

        return Result<CalendarCompanyView>.Success(new CalendarCompanyView(
            company,
            [.. rows.Trainings
                .Select(training => training.OnCalendar())
                .Where(training => query.Choice.ShowsTraining(training.IsOut))
                .OrderBy(training => training.When.First)
                .ThenBy(training => training.Title, StringComparer.Ordinal)]));
    }
}
