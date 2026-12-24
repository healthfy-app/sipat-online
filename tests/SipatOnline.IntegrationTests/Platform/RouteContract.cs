using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// One line of text per route and method: path, access, rate limit, antiforgery, size limits, the application's own
/// metadata and the inputs the ApiExplorer describes.
/// </summary>
internal static class RouteContract
{
    public static IReadOnlyList<string> Lines(IServiceProvider services)
    {
        var inputs = Inputs(services.GetRequiredService<IApiDescriptionGroupCollectionProvider>());
        return services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint => Methods(endpoint).Select(method => Line(method, endpoint, inputs)))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static IEnumerable<string> Methods(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods is { Count: > 0 } methods ? methods : ["ANY"];

    private static string Line(string method, RouteEndpoint endpoint, Dictionary<(string Method, string Path), string> inputs)
    {
        var path = (endpoint.RoutePattern.RawText ?? "?").TrimStart('/');
        var metadata = endpoint.Metadata;
        return $"{method} /{path} | auth={Auth(metadata)} | rate={Rate(metadata)} | csrf={Csrf(metadata)}"
            + $" | limits={Limits(metadata)} | meta={Own(metadata)} | in={inputs.GetValueOrDefault((method, path), "?")}";
    }

    private static string Auth(EndpointMetadataCollection metadata)
    {
        if (metadata.GetMetadata<IAllowAnonymous>() is not null) return "anonymous";

        var parts = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var data in metadata.GetOrderedMetadata<IAuthorizeData>())
        {
            if (!string.IsNullOrEmpty(data.Policy)) parts.Add("policy:" + data.Policy);
            if (!string.IsNullOrEmpty(data.Roles)) parts.Add("roles:" + data.Roles);
            if (!string.IsNullOrEmpty(data.AuthenticationSchemes)) parts.Add("schemes:" + data.AuthenticationSchemes);
            if (string.IsNullOrEmpty(data.Policy) && string.IsNullOrEmpty(data.Roles) && string.IsNullOrEmpty(data.AuthenticationSchemes)) parts.Add("user");
        }

        var requirements = metadata.GetOrderedMetadata<AuthorizationPolicy>().SelectMany(policy => policy.Requirements)
            .Concat(metadata.GetOrderedMetadata<IAuthorizationRequirementData>().SelectMany(data => data.GetRequirements()));
        foreach (var requirement in requirements)
        {
            parts.Add(requirement is RolesAuthorizationRequirement roles
                ? "roles:" + string.Join('+', roles.AllowedRoles.Order(StringComparer.Ordinal))
                : requirement.GetType().Name);
        }

        return parts.Count == 0 ? "open" : string.Join(',', parts);
    }

    private static string Rate(EndpointMetadataCollection metadata) =>
        metadata.GetMetadata<DisableRateLimitingAttribute>() is not null ? "off"
        : metadata.GetMetadata<EnableRateLimitingAttribute>() is { } enable ? enable.PolicyName ?? "custom"
        : "-";

    private static string Csrf(EndpointMetadataCollection metadata) =>
        metadata.GetMetadata<IAntiforgeryMetadata>() is { } antiforgery ? (antiforgery.RequiresValidation ? "yes" : "no") : "-";

    private static string Limits(EndpointMetadataCollection metadata)
    {
        var parts = new List<string>();
        if (metadata.GetMetadata<IRequestSizeLimitMetadata>() is { } size)
            parts.Add("body:" + (size.MaxRequestBodySize?.ToString(CultureInfo.InvariantCulture) ?? "none"));
        if (metadata.GetMetadata<IFormOptionsMetadata>() is { } form)
        {
            parts.AddRange(typeof(IFormOptionsMetadata).GetProperties()
                .Select(property => (property.Name, Value: property.GetValue(form)))
                .Where(item => item.Value is not null && !item.Value.Equals(typeof(FormOptions).GetProperty(item.Name)?.GetValue(DefaultForm)))
                .Select(item => $"form.{JsonNamingPolicy.CamelCase.ConvertName(item.Name)}:{Convert.ToString(item.Value, CultureInfo.InvariantCulture)}")
                .Order(StringComparer.Ordinal));
        }

        return parts.Count == 0 ? "-" : string.Join(',', parts);
    }

    /// <summary>Only the form limits a route changes are worth a line: the defaults would repeat on every upload route.</summary>
    private static readonly FormOptions DefaultForm = new();

    /// <summary>Metadata from the application's own assemblies: whatever it attaches to a route shows here.</summary>
    private static string Own(EndpointMetadataCollection metadata)
    {
        var own = metadata.Where(item => IsOwn(item.GetType()))
            .Select(item => item.ToString() ?? item.GetType().Name)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
        return own.Count == 0 ? "-" : string.Join(',', own);
    }

    private static Dictionary<(string Method, string Path), string> Inputs(IApiDescriptionGroupCollectionProvider provider)
    {
        var inputs = new Dictionary<(string Method, string Path), string>();
        foreach (var description in provider.ApiDescriptionGroups.Items.SelectMany(group => group.Items))
        {
            var parameters = description.ParameterDescriptions
                .Select(parameter => $"{parameter.Name}:{parameter.Source?.Id ?? "?"}:{Shape(parameter)}")
                .ToList();
            inputs.TryAdd((description.HttpMethod ?? "ANY", (description.RelativePath ?? "").TrimStart('/')),
                parameters.Count == 0 ? "-" : string.Join(',', parameters));
        }

        return inputs;
    }

    private static string Shape(ApiParameterDescription parameter) =>
        parameter.Source?.Id is "Body" or "Form" && IsOwn(parameter.Type)
            ? "{" + string.Join(',', parameter.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.GetIndexParameters().Length == 0)
                .Select(property => $"{JsonNamingPolicy.CamelCase.ConvertName(property.Name)}:{TypeName(property.PropertyType)}")
                .Order(StringComparer.Ordinal)) + "}"
            : TypeName(parameter.Type);

    private static string TypeName(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } inner) return TypeName(inner) + "?";
        if (type.IsArray) return TypeName(type.GetElementType()!) + "[]";
        if (!type.IsGenericType) return type.Name;
        return $"{type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(',', type.GetGenericArguments().Select(TypeName))}>";
    }

    private static bool IsOwn(Type type) =>
        type.Assembly.GetName().Name?.StartsWith("SipatOnline.", StringComparison.Ordinal) == true;
}
