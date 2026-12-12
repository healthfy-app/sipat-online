using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// The GET routes a company reaches (under /api, outside /api/platform), each with the query parameters that take one
/// of company B's ids, as "{name}" placeholders for <see cref="CrossCompanyIds.Expand"/>.
/// </summary>
internal static class CrossCompanyProbe
{
    public static IReadOnlyList<string> GetRoutes(IServiceProvider services) => Routes(services, _ => true);

    /// <summary>The routes that answer without sign-in: public on purpose, as OpenDoorsTests lists them.</summary>
    public static IReadOnlyList<string> OpenRoutes(IServiceProvider services) =>
        Routes(services, endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null);

    private static List<string> Routes(IServiceProvider services, Func<RouteEndpoint, bool> include)
    {
        var queries = services.GetRequiredService<IApiDescriptionGroupCollectionProvider>().ApiDescriptionGroups.Items
            .SelectMany(group => group.Items)
            .Where(description => description.HttpMethod == "GET")
            .GroupBy(description => "/" + (description.RelativePath ?? "").TrimStart('/'), StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.First().ParameterDescriptions
                    .Where(parameter => parameter.Source?.Id == "Query" && CrossCompanyIds.Knows(parameter.Name))
                    .Select(parameter => $"{parameter.Name}={{{parameter.Name}}}")
                    .ToList(),
                StringComparer.Ordinal);

        return services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains("GET") == true && include(endpoint))
            .Select(endpoint => "/" + (endpoint.RoutePattern.RawText ?? "").TrimStart('/'))
            .Where(path => path.StartsWith("/api/", StringComparison.Ordinal) && !path.StartsWith("/api/platform/", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .Select(path => queries.GetValueOrDefault(path) is { Count: > 0 } query ? $"{path}?{string.Join('&', query)}" : path)
            .Order(StringComparer.Ordinal)
            .ToList();
    }
}
