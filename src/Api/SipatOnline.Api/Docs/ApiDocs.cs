using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

namespace SipatOnline.Api.Docs;

/// <summary>
/// The API described (OpenAPI) and the page that shows it (Scalar), for the operation alone. What each route takes, who may
/// call it and what it is for are read from the code itself, so the page follows every change with nothing to write by hand.
/// </summary>
internal static class ApiDocs
{
    /// <summary>Among the operation's routes: only its own address answers there, and only to its people.</summary>
    public const string Address = "/api/platform/docs";

    private const string Document = "/{documentName}.json";
    private const string Session = "/session.js";

    public static IServiceCollection AddApiDocs(this IServiceCollection services)
    {
        services.AddOptions<ApiDocsOptions>().BindConfiguration(ApiDocsOptions.SectionName);
        services.AddSingleton<CodeComments>();
        return services.AddOpenApi(options =>
        {
            options.AddSchemaTransformer<ShapeDescription>();
            options.AddOperationTransformer<RouteDescription>();
            options.AddDocumentTransformer<ApiOverview>();
        });
    }

    public static IEndpointRouteBuilder MapApiDocs(this IEndpointRouteBuilder endpoints)
    {
        var docs = endpoints.MapGroup(Address).RequireAuthorization("ManagePlatform").ExcludeFromDescription();
        docs.MapOpenApi(Document);
        docs.MapGet(Session, () => TypedResults.Stream(typeof(ApiDocs).Assembly.GetManifestResourceStream(typeof(ApiDocs), "session.js")!, "text/javascript"));
        docs.MapScalarApiReference(string.Empty, Show);
        ((IEndpointConventionBuilder)docs).Finally(CloseToOthers);
        return endpoints;
    }

    /// <summary>Scalar leaves the files of its page open to anyone; here they answer only whoever sees the page.</summary>
    private static void CloseToOthers(EndpointBuilder route)
    {
        foreach (var open in route.Metadata.OfType<IAllowAnonymous>().ToArray()) route.Metadata.Remove(open);
    }

    /// <summary>Everything the page needs comes from here, and the browser holds it to that.</summary>
    private static void Show(ScalarOptions page, HttpContext context)
    {
        var word = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        context.Response.Headers.ContentSecurityPolicy = OnlyFromHere(word);
        page.WithTitle(ApiDocsWords.Title)
            .WithNonce(word)
            .WithOpenApiRoutePattern(Address + Document)
            .WithJavaScriptConfiguration(Address + Session)
            .WithLocalization(new ScalarLocalizationOptions { Locale = ApiDocsWords.Language })
            .DisableTelemetry().DisableAgent().DisableMcp().HideOpenInAiLinks().HideClientButton().HideDeveloperTools();
        page.OperationTitleSource = OperationTitleSource.Path;
        page.HideTestRequestButton = !context.RequestServices.GetRequiredService<IOptions<ApiDocsOptions>>().Value.SendsRequests;
    }

    /// <summary>
    /// The page runs the scripts of this address and the ones that carry this visit's word, and talks to no other address.
    /// Only its styles are free: it writes them as it draws itself.
    /// </summary>
    private static string OnlyFromHere(string word) =>
        $"default-src 'none'; script-src 'self' 'nonce-{word}'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; " +
        "connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
}
