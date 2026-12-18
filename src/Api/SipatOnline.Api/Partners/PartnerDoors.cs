namespace SipatOnline.Api;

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

    public static bool Open(HttpRequest request) =>
        request.Headers.ContainsKey(PlatformCompanyContextMiddleware.HeaderName)
            ? OfItsCompanies.Any(path => request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase))
            : Own.Any(path => request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase));
}
