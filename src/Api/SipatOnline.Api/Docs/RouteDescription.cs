using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using SipatOnline.Api.Middleware;

namespace SipatOnline.Api.Docs;

/// <summary>Says of each route what it is for, who may call it and how it refuses.</summary>
internal sealed class RouteDescription(CodeComments comments) : IOpenApiOperationTransformer
{
    public const string Refusal = "Refusal";

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var route = new RouteFacts(context.Description);
        operation.Description = ApiDocsWords.Route(operation.Description ?? (route.UseCase is { } useCase ? comments.Of(useCase) : null), route);
        operation.Extensions = new Dictionary<string, IOpenApiExtension> { ["x-badges"] = new JsonNodeExtension(Badges(route)) };
        operation.Tags = new HashSet<OpenApiTagReference>
        {
            new(ApiMenu.Entry(ApiAreaNames.Of(route.Path), ApiAreaNames.Subject(route.Tag)), context.Document)
        };
        if (route.TakesCompany) (operation.Parameters ??= []).Add(Company());
        Answer(operation, route, context.Document);
        return Task.CompletedTask;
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

    /// <summary>A route that does not say what it answers is not said to answer 200 with nothing.</summary>
    private static void Answer(OpenApiOperation operation, RouteFacts route, OpenApiDocument? document)
    {
        operation.Responses ??= [];
        if (!route.SaysAnswer)
        {
            operation.Responses.Clear();
            operation.Responses["2XX"] = new OpenApiResponse { Description = ApiDocsWords.Success };
        }

        operation.Responses["4XX"] = new OpenApiResponseReference(Refusal, document);
    }
}
