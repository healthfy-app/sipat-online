using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace SipatOnline.IntegrationTests.Platform;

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

    /// <summary>The guids these routes take, in the path or in the query, that no id of B is known for: each as "route: name".</summary>
    public static IReadOnlyList<string> Unknown(IServiceProvider services, Func<string, bool> known) =>
        Paths(services, _ => true).SelectMany(path => Guids(path, Described(services).GetValueOrDefault(path)).Where(name => !known(name)).Select(name => $"{path}: {name}"))
            .Order(StringComparer.Ordinal).ToList();

    private static IEnumerable<string> Guids(string path, ApiDescription? description) =>
        RoutePatternFactory.Parse(path).Parameters.Where(parameter => parameter.ParameterPolicies.Any(policy => policy.Content == "guid"))
            .Select(parameter => parameter.Name)
            .Concat((description?.ParameterDescriptions ?? []).Where(parameter => parameter.Source?.Id == "Query" && IsGuid(parameter.Type)).Select(parameter => parameter.Name))
            .Distinct(StringComparer.Ordinal);

    private static bool IsGuid(Type? type) => type is not null && (Nullable.GetUnderlyingType(type) ?? type) == typeof(Guid);

    private static Dictionary<string, ApiDescription> Described(IServiceProvider services) =>
        services.GetRequiredService<IApiDescriptionGroupCollectionProvider>().ApiDescriptionGroups.Items
            .SelectMany(group => group.Items)
            .Where(description => description.HttpMethod == "GET")
            .GroupBy(description => "/" + (description.RelativePath ?? "").TrimStart('/'), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

    private static List<string> Routes(IServiceProvider services, Func<RouteEndpoint, bool> include)
    {
        var described = Described(services);
        return Paths(services, include)
            .Select(path => string.Join('&', (described.GetValueOrDefault(path)?.ParameterDescriptions ?? [])
                    .Where(parameter => parameter.Source?.Id == "Query" && CrossCompanyIds.Knows(parameter.Name))
                    .Select(parameter => $"{parameter.Name}={{{parameter.Name}}}")) is { Length: > 0 } query ? $"{path}?{query}" : path)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static IEnumerable<string> Paths(IServiceProvider services, Func<RouteEndpoint, bool> include) =>
        services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains("GET") == true && include(endpoint))
            .Select(endpoint => "/" + (endpoint.RoutePattern.RawText ?? "").TrimStart('/'))
            .Where(path => path.StartsWith("/api/", StringComparison.Ordinal) && !path.StartsWith("/api/platform/", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal);
}
