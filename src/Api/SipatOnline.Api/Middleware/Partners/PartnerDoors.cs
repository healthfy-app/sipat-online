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
    ];

    private static readonly string[] OfItsCompanies =
    [
        "/api/admin",
        "/api/tenant/branding",
        "/api/tenant/certificate-template",
    ];

    /// <summary>The company the manager's screen is in, for what an image or a video asks: they send no header.</summary>
    public const string CompanyCookie = "sipat-company";

    public static bool Open(HttpRequest request)
    {
        // a file of the company (a cover, a video) is read by the browser itself: its company comes by the cookie, for
        // reading only; who may read it is decided after sign-in, as for the header
        if (!request.Headers.ContainsKey(PlatformCompanyContextMiddleware.HeaderName) && HttpMethods.IsGet(request.Method) &&
            request.Path.StartsWithSegments("/api/admin", StringComparison.OrdinalIgnoreCase) &&
            request.Cookies.TryGetValue(CompanyCookie, out var company) && Guid.TryParse(company, out _))
            request.Headers[PlatformCompanyContextMiddleware.HeaderName] = company;
        return request.Headers.ContainsKey(PlatformCompanyContextMiddleware.HeaderName)
            ? OfItsCompanies.Any(path => request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase))
            : Own.Any(path => request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase));
    }
}
