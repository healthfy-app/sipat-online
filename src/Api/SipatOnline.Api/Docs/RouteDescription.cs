using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using SipatOnline.Api.Middleware;

namespace SipatOnline.Api.Docs;

/// <summary>Says of each route what it is for, who may call it and how it refuses.</summary>
internal sealed class RouteDescription(CodeComments comments) : IOpenApiOperationTransformer
{
    public const string Refusal = "Refusal";

    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var route = new RouteFacts(context.Description);
        operation.Description = ApiDocsWords.Route(operation.Description ?? (route.UseCase is { } useCase ? comments.Of(useCase) : null), route);
        operation.Extensions = new Dictionary<string, IOpenApiExtension> { ["x-badges"] = new JsonNodeExtension(Badges(route)) };
        operation.Tags = new HashSet<OpenApiTagReference>
        {
            new(ApiMenu.Entry(ApiAreaNames.Of(route.Path), ApiAreaNames.Subject(route.Tag)), context.Document)
        };
        if (route.TakesCompany) (operation.Parameters ??= []).Add(Company());
        foreach (var same in route.Shapes)
        {
            if (operation.Responses?.GetValueOrDefault(same.Key.ToString(CultureInfo.InvariantCulture))?.Content is not { } bodies) continue;
            var shapes = await ShapesAsync(same, context, cancellationToken);
            foreach (var body in bodies.Values) body.Schema = new OpenApiSchema { AnyOf = shapes };
        }

        (operation.Responses ??= [])["4XX"] = new OpenApiResponseReference(Refusal, context.Document);
    }

    /// <summary>Every shape an answer may come in: left alone, the generator keeps only the last one.</summary>
    private static async Task<List<IOpenApiSchema>> ShapesAsync(IEnumerable<Type> types, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var shapes = new List<IOpenApiSchema>();
        foreach (var type in types.Distinct())
        {
            context.Document!.AddComponent(type.Name, await context.GetOrCreateSchemaAsync(type, null, cancellationToken));
            shapes.Add(new OpenApiSchemaReference(type.Name, context.Document));
        }

        return shapes;
    }

    private static JsonArray Badges(RouteFacts route)
    {
        var badges = new JsonArray(Badge(ApiDocsWords.Who(route.Permissions)));
        if (route.Plan is { } plan) badges.Add(Badge(ApiDocsWords.From(plan)));
        return badges;
    }

    private static JsonNode Badge(string text) => new JsonObject { ["name"] = text };

    private static OpenApiParameter Company() => new()
    {
        Name = PlatformCompanyContextMiddleware.HeaderName,
        In = ParameterLocation.Header,
        Description = ApiDocsWords.Company,
        Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" }
    };
}
