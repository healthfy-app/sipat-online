using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// A month of the calendar with a line for each company: the days it has training on and the whole time it is open, to
/// the day it closes. The lines come a page at a time, so the answer is no longer with a thousand companies than with a
/// hundred; who has training in the month comes first.
/// </summary>
public sealed class GetCalendarPeriods(ICurrentActor actor, ITenantContext tenantContext, ISipatCalendarQueries calendar, TimeProvider clock)
    : IUseCase<GetCalendarPeriodsQuery, CalendarPeriodsView>
{
    public async Task<Result<CalendarPeriodsView>> HandleAsync(GetCalendarPeriodsQuery query, CancellationToken cancellationToken)
    {
        // inside a company the filter would show only that company's: the calendar is of all of them, or of nobody
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return SipatCalendarErrors.Forbidden;
        if (!query.Page.IsValid) return SipatsErrors.InvalidPage;

        var today = Brasilia.Today(clock);
        var span = CalendarSpan.Of(query.Month, 1, today);
        if (!span.IsSuccess) return span.Error;

        var (trainings, rows) = await calendar.ReadShownAsync(span.Value, query.Choice, cancellationToken);
        var search = query.Search?.Trim();
        // the companies were read by name: that is the order of two lines that start on the same day
        var companies = rows.Companies.Select((company, place) => (Company: company, Place: place)).ToDictionary(item => item.Company.Id);
        var lines = CompanyPeriod.Of(span.Value, trainings)
            .Select(period => (Period: period, companies[period.CompanyId].Company, companies[period.CompanyId].Place))
            // compared here and not by the database, which tells "Dônima" from "Donima"
            .Where(line => string.IsNullOrEmpty(search) || Portuguese.Finds(line.Company.Name, search))
            .OrderBy(line => line.Period, CompanyPeriod.ByStart)
            .ThenBy(line => line.Place)
            .Select(line => new CalendarPeriodLine(line.Company, line.Period))
            .ToList();

        return Result<CalendarPeriodsView>.Success(new CalendarPeriodsView(
            today,
            span.Value,
            query.Page.Of([.. lines.Skip(query.Page.Offset).Take(query.Page.Limit)], lines.Count)));
    }
}
