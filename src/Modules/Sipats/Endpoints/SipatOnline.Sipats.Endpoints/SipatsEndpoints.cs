using Microsoft.AspNetCore.Routing;
using SipatOnline.Sipats.Endpoints.Calendar;
using SipatOnline.Sipats.Endpoints.SipatEvents;
using SipatOnline.Sipats.Endpoints.TrainingLinks;

namespace SipatOnline.Sipats.Endpoints;

/// <summary>The routes of the Sipats module. The host maps them with one call.</summary>
public static class SipatsEndpoints
{
    public static IEndpointRouteBuilder MapSipatsEndpoints(this IEndpointRouteBuilder endpoints) => endpoints
        .MapSipatEventEndpoints()
        .MapTrainingLinkEndpoints()
        .MapSipatCalendarEndpoints();
}
