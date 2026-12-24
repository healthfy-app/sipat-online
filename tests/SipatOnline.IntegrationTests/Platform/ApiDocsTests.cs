using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>The page of the API: only the operation sees it, and it has every route. Needs no database.</summary>
public sealed partial class ApiDocsTests
{
    private const string Page = "https://ops.localhost/api/platform/docs";

    [Theory]
    [InlineData(Page, HttpStatusCode.Unauthorized)]
    [InlineData(Page + "/v1.json", HttpStatusCode.Unauthorized)]
    [InlineData(Page + "/scalar.js", HttpStatusCode.Unauthorized)]
    [InlineData("https://integration-test.localhost/api/platform/docs", HttpStatusCode.NotFound)]
    public async Task Nobody_without_the_operations_session_sees_it(string address, HttpStatusCode expected)
    {
        await using var factory = new SipatOnlineApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(address));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Every_route_is_on_it_with_what_it_is_for_who_calls_it_and_a_place_in_the_menu()
    {
        await using var factory = new SipatOnlineApiFactory();
        var document = await DocumentAsync(factory);
        var routes = factory.Services.GetServices<EndpointDataSource>().SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()
            .Where(route => route.RoutePattern.RawText!.TrimStart('/').StartsWith("api/", StringComparison.Ordinal) && !Address(route).StartsWith(new Uri(Page).AbsolutePath, StringComparison.Ordinal))
            .ToArray();
        var documented = document["paths"]!.AsObject().Where(path => path.Key.StartsWith("/api/", StringComparison.Ordinal))
            .SelectMany(path => path.Value!.AsObject().Select(operation => (Name: $"{operation.Key.ToUpperInvariant()} {path.Key.TrimEnd('/')}", Says: operation.Value!)))
            .ToArray();

        Assert.Equal(routes.SelectMany(route => Methods(route).Select(method => $"{method} {Address(route)}")).Order(), documented.Select(route => route.Name).Order());
        Assert.Empty(documented.Where(route => route.Says["description"]!.GetValue<string>().StartsWith('-')).Select(route => route.Name));
        Assert.Empty(documented.Where(route => route.Says["x-badges"]!.AsArray().Count == 0).Select(route => route.Name));
        // a tag nobody gave a Portuguese name is shown as it is in the code; only this one is written the same
        Assert.Equal(["Chat"], routes.SelectMany(route => route.Metadata.GetMetadata<ITagsMetadata>()!.Tags).Distinct().Intersect(
            document["tags"]!.AsArray().Select(tag => tag!["x-displayName"]!.GetValue<string>())));
    }

    [Fact]
    public async Task It_asks_nothing_of_anybody_else()
    {
        await using var factory = new SipatOnlineApiFactory();
        await using var open = factory.WithWebHostBuilder(host => host.ConfigureTestServices(services => services.AddSingleton<IPolicyEvaluator, OpenDoors>()));
        using var client = open.CreateClient();

        using var page = await client.GetAsync(new Uri(Page));
        var shown = await page.Content.ReadAsStringAsync();
        var asked = Asked().Matches(shown).Select(match => new Uri(page.RequestMessage!.RequestUri!, match.Groups[1].Value)).ToArray();

        // the browser is told so: no other address is named, and every script carries the word of this visit
        var policy = Assert.Single(page.Headers.GetValues("Content-Security-Policy"));
        Assert.DoesNotContain(".", policy);
        var word = Word().Match(policy).Groups[1].Value;
        Assert.All(Script().Matches(shown), script => Assert.Contains($"nonce=\"{word}\"", WebUtility.HtmlDecode(script.Value)));
        Assert.NotEmpty(asked);
        foreach (var address in asked)
        {
            using var answer = await client.GetAsync(address);
            Assert.True(address.Host == "ops.localhost" && answer.IsSuccessStatusCode, $"{address} {answer.StatusCode}");
        }
    }

    private static async Task<JsonNode> DocumentAsync(SipatOnlineApiFactory factory)
    {
        var described = await factory.Services.GetRequiredKeyedService<IOpenApiDocumentProvider>("v1").GetOpenApiDocumentAsync();
        return JsonNode.Parse(await described.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1))!;
    }

    private static string Address(RouteEndpoint route) => "/" + Constraint().Replace(route.RoutePattern.RawText!, "{$1}").Trim('/');

    private static IEnumerable<string> Methods(RouteEndpoint route) => route.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods;

    [GeneratedRegex(@"\{\*{0,2}(\w+)[^}]*\}")]
    private static partial Regex Constraint();

    [GeneratedRegex("(?:src|href)=\"([^\"]+)\"")]
    private static partial Regex Asked();

    [GeneratedRegex("'nonce-([^']+)'")]
    private static partial Regex Word();

    [GeneratedRegex("<script[^>]*>")]
    private static partial Regex Script();
}
