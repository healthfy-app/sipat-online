using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Sipats.Application.Calendar;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>The operation's calendar: when every company's trainings happen, and until when they and the companies are open.</summary>
public static class SipatCalendarEndpoints
{
    public static IEndpointRouteBuilder MapSipatCalendarEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform").RequireAuthorization("ManagePlatform").WithTags("Platform operations");
        MapDays(platform);
        MapCompanies(platform);
        return endpoints;
    }

    /// <summary>The calendar by its days: some months of it, a year in numbers, a month with a line for each company, and a day.</summary>
    private static void MapDays(RouteGroupBuilder platform)
    {
        platform.MapGet("/sipat-calendar", async (
                DateOnly? from,
                int? months,
                IUseCase<GetSipatCalendarQuery, SipatCalendarView> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetSipatCalendarQuery(from, months), cancellationToken))
                .ToHttp(calendar => TypedResults.Ok(SipatCalendarResponse.Of(calendar))))
            .WithName("GetSipatCalendar");

        platform.MapGet("/sipat-calendar/years/{year:int}", async (
                int year,
                bool? drafts,
                bool? demos,
                IUseCase<GetCalendarYearQuery, CalendarYearView> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetCalendarYearQuery(year, ChoiceOf(drafts, demos)), cancellationToken))
                .ToHttp(view => TypedResults.Ok(CalendarYearResponse.Of(view))))
            .WithName("GetSipatCalendarYear");

        // the month is said by any day of it, as the months of the calendar above
        platform.MapGet("/sipat-calendar/months/{month}/companies", async (
                DateOnly month,
                bool? drafts,
                bool? demos,
                string? search,
                int? offset,
                int? limit,
                IUseCase<GetCalendarPeriodsQuery, CalendarPeriodsView> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(
                new GetCalendarPeriodsQuery(month, ChoiceOf(drafts, demos), search, new PageRequest(offset ?? 0, limit ?? PageRequest.MaximumLimit)),
                cancellationToken))
                .ToHttp(view => TypedResults.Ok(CalendarPeriodsResponse.Of(view))))
            .WithName("GetSipatCalendarPeriods");

        platform.MapGet("/sipat-calendar/days/{day}", async (
                DateOnly day,
                bool? drafts,
                bool? demos,
                IUseCase<GetCalendarDayQuery, CalendarDayView> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetCalendarDayQuery(day, ChoiceOf(drafts, demos)), cancellationToken))
                .ToHttp(view => TypedResults.Ok(CalendarDayDetailResponse.Of(view))))
            .WithName("GetSipatCalendarDay");
    }

    /// <summary>The calendar by its companies: the ones a name finds, and one of them alone.</summary>
    private static void MapCompanies(RouteGroupBuilder platform)
    {
        platform.MapGet("/sipat-calendar/companies", async (
                string? search,
                bool? drafts,
                bool? demos,
                IUseCase<FindCalendarCompaniesQuery, FoundCalendarCompanies> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(new FindCalendarCompaniesQuery(search, ChoiceOf(drafts, demos)), cancellationToken))
                .ToHttp(view => TypedResults.Ok(FoundCalendarCompaniesResponse.Of(view))))
            .WithName("FindSipatCalendarCompanies");

        platform.MapGet("/sipat-calendar/companies/{companyId:guid}", async (
                Guid companyId,
                bool? drafts,
                bool? demos,
                IUseCase<GetCalendarCompanyQuery, CalendarCompanyView> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetCalendarCompanyQuery(companyId, ChoiceOf(drafts, demos)), cancellationToken))
                .ToHttp(view => TypedResults.Ok(CalendarCompanyDetailResponse.Of(view))))
            .WithName("GetSipatCalendarCompany");
    }

    /// <summary>With nothing said, drafts are on the calendar and demonstrations are not.</summary>
    private static CalendarChoice ChoiceOf(bool? drafts, bool? demos) => new(drafts ?? true, demos ?? false);
}
