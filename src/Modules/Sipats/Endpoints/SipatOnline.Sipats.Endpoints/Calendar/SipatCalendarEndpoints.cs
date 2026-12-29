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

        platform.MapGet("/sipat-calendar/days/{day}", async (
                DateOnly day,
                bool? drafts,
                bool? demos,
                IUseCase<GetCalendarDayQuery, CalendarDayView> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetCalendarDayQuery(day, ChoiceOf(drafts, demos)), cancellationToken))
                .ToHttp(view => TypedResults.Ok(CalendarDayDetailResponse.Of(view))))
            .WithName("GetSipatCalendarDay");

        platform.MapGet("/sipat-calendar/companies", async (
                string? search,
                IUseCase<FindCalendarCompaniesQuery, FoundCalendarCompanies> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(new FindCalendarCompaniesQuery(search), cancellationToken))
                .ToHttp(view => TypedResults.Ok(FoundCalendarCompaniesResponse.Of(view))))
            .WithName("FindSipatCalendarCompanies");

        platform.MapGet("/sipat-calendar/companies/{companyId:guid}", async (
                Guid companyId,
                IUseCase<GetCalendarCompanyQuery, CalendarCompanyView> read,
                CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetCalendarCompanyQuery(companyId), cancellationToken))
                .ToHttp(view => TypedResults.Ok(CalendarCompanyDetailResponse.Of(view))))
            .WithName("GetSipatCalendarCompany");

        return endpoints;
    }

    /// <summary>With nothing said, drafts are on the calendar and demonstrations are not.</summary>
    private static CalendarChoice ChoiceOf(bool? drafts, bool? demos) => new(drafts ?? true, demos ?? false);
}
