using SipatOnline.Api.Endpoints.ClientError;
using SipatOnline.Api.Endpoints.WebVitals;

namespace SipatOnline.Api.Middleware.Partners;

/// <summary>
/// What answers at a partner's address. The partner has no trainings, participants or chat of its own: its address signs its
/// managers in, paints its brand and serves its panel. A company's doors open there only for one of its companies, named
/// in the company header (checked after sign-in, in the company context).
/// </summary>
public static class PartnerDoors
{
    private static readonly string[] Own =
    [
        "/api/identity",
        "/api/tenant/branding",
        "/api/tenant/logo",
        "/api/tenant/banner",
        "/api/partner",
        // what a page tells of itself: without it nobody knows the panel broke, or is slow
        ClientErrorEndpoints.Path,
        WebVitalsEndpoints.Path,
    ];

    /// <summary>The pictures of the people of the company; only read (<see cref="PartnerAllowList"/>).</summary>
    private const string Pictures = "/api/profile/picture";

    private static readonly string[] OfItsCompanies =
    [
        "/api/admin",
        Pictures,
        "/api/tenant/branding",
        "/api/tenant/certificate-template",
    ];

    /// <summary>The company the manager's screen is in, for what an image or a video asks: they send no header.</summary>
    public const string CompanyCookie = "sipat-company";

    /// <summary>The company of one cover, said in its own address, on a page that shows many companies together.</summary>
    public const string CompanyOfTheFile = "company";

    /// <summary>
    /// A file of the company (a cover, a video, a person's picture) is read by the browser itself: its company comes in its
    /// address or by the cookie and is written in the header, for reading only. Who may read it is decided after sign-in, as
    /// for a header the page sent.
    /// </summary>
    public static void TakeCompanyOfTheScreen(HttpRequest request)
    {
        if (!request.Headers.ContainsKey(PlatformCompanyContextMiddleware.HeaderName) && HttpMethods.IsGet(request.Method) &&
            (request.Path.StartsWithSegments("/api/admin", StringComparison.OrdinalIgnoreCase) ||
                request.Path.StartsWithSegments(Pictures, StringComparison.OrdinalIgnoreCase)) &&
            (Company(request.Query[CompanyOfTheFile]) ?? Company(request.Cookies[CompanyCookie])) is { } company)
            request.Headers[PlatformCompanyContextMiddleware.HeaderName] = company;
    }

    private static string? Company(string? said) => Guid.TryParse(said, out _) ? said : null;

    /// <summary>Whether the request goes to a door that exists at a partner's address.</summary>
    public static bool AreOpenTo(HttpRequest request) =>
        (request.Headers.ContainsKey(PlatformCompanyContextMiddleware.HeaderName) ? OfItsCompanies : Own)
            .Any(path => request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase));
}
