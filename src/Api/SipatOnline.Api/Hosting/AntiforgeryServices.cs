namespace SipatOnline.Api.Hosting;

/// <summary>The token every write of a session carries; who asks for it is <see cref="Middleware.ApiAntiforgeryMiddleware"/>.</summary>
internal static class AntiforgeryServices
{
    public const string HeaderName = "X-CSRF-TOKEN";

    public static IServiceCollection AddAntiforgeryToken(this IServiceCollection services) => services.AddAntiforgery(options =>
    {
        options.HeaderName = HeaderName;
        options.Cookie.Name = "__Host-SipatOnline.Antiforgery";
        options.Cookie.Path = "/";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
    });
}
