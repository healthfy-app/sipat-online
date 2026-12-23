using SipatOnline.Api.Endpoints.WebVitals;
using SipatOnline.Infrastructure;

namespace SipatOnline.Api.Endpoints;

/// <summary>What the browsers tell the API about themselves: their errors, and how fast the pages are on them.</summary>
internal static class BrowserReportServices
{
    public static IServiceCollection AddBrowserReports(this IServiceCollection services)
    {
        services.AddSingleton<WebVitalsMeter>();
        return services.AddUseCases(typeof(BrowserReportServices).Assembly);
    }
}
