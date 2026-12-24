using SipatOnline.Api.Docs;
using SipatOnline.Api.Endpoints;
using SipatOnline.Api.Hosting.Health;
using SipatOnline.Api.Hosting.Proxies;
using SipatOnline.Api.Hosting.RequestRates;

namespace SipatOnline.Api.Hosting;

/// <summary>
/// What the API needs to speak HTTP, whatever the modules do: its description, the shape of its refusals, its health, the
/// proxies it believes, the token of its writes, the flood guards of its open doors and what the browsers tell it.
/// </summary>
internal static class HttpServices
{
    public static WebApplicationBuilder AddSipatHttp(this WebApplicationBuilder builder)
    {
        builder.Services.AddApiDocs();
        builder.Services.AddProblemDetails();
        builder.Services.AddSipatHealthChecks();
        builder.Services.AddTrustedProxies();
        builder.Services.AddAntiforgeryToken();
        builder.Services.AddRequestRates();
        builder.Services.AddBrowserReports();
        return builder;
    }
}
