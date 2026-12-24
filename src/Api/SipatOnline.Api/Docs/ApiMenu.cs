using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace SipatOnline.Api.Docs;

/// <summary>The menu of the page, on two levels: whose address it is, and the subject. A subject of two areas is two entries.</summary>
internal static class ApiMenu
{
    private const string Between = " · ";

    public static string Entry(string area, string subject) => area + Between + subject;

    /// <summary>The entries the routes ended in, each shown by its subject and under its area.</summary>
    public static void Write(OpenApiDocument document)
    {
        var entries = document.Paths.Values.SelectMany(path => path.Operations?.Values ?? Enumerable.Empty<OpenApiOperation>())
            .SelectMany(operation => operation.Tags ?? Enumerable.Empty<OpenApiTagReference>())
            .Select(tag => tag.Reference.Id!)
            .Distinct()
            .Order(StringComparer.CurrentCulture)
            .ToArray();
        document.Tags = entries.Select(entry => new OpenApiTag
        {
            Name = entry,
            Extensions = new Dictionary<string, IOpenApiExtension> { ["x-displayName"] = new JsonNodeExtension(entry.Split(Between)[1]) }
        }).ToHashSet();
        (document.Extensions ??= new Dictionary<string, IOpenApiExtension>())["x-tagGroups"] = new JsonNodeExtension(new JsonArray(ApiAreaNames.InOrder
            .Select(area => new JsonObject
            {
                ["name"] = area,
                ["tags"] = new JsonArray([.. entries.Where(entry => entry.StartsWith(area + Between, StringComparison.Ordinal)).Select(entry => JsonValue.Create(entry))])
            })
            .ToArray<JsonNode?>()));
    }
}
