using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Sipats.Application.Calendar;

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

        return endpoints;
    }
}
