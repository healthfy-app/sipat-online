using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace SipatOnline.Api.Docs;

/// <summary>What is said once for the whole API: its name, how a session writes, the menu and the shape of every refusal.</summary>
internal sealed class ApiOverview : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info.Title = ApiDocsWords.Title;
        document.Info.Description = ApiDocsWords.Introduction;
        // the version of the platform counts the deploys, and only the portal's image is told it: none is better than a wrong one
        document.Info.Version = string.Empty;
        ApiMenu.Write(document);
        document.AddComponent<IOpenApiResponse>(RouteDescription.Refusal, Refusal());
        return Task.CompletedTask;
    }

    private static OpenApiResponse Refusal() => new()
    {
        Description = ApiDocsWords.Refusal,
        Content = new Dictionary<string, OpenApiMediaType>
        {
            ["application/problem+json"] = new()
            {
                Schema = new OpenApiSchema
                {
                    Type = JsonSchemaType.Object,
                    Properties = new Dictionary<string, IOpenApiSchema>
                    {
                        ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
                        ["title"] = Text(),
                        ["detail"] = Text(),
                        ["code"] = Text()
                    }
                }
            }
        }
    };

    private static OpenApiSchema Text() => new() { Type = JsonSchemaType.String };
}
