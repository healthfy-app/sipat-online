using System.Reflection;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace SipatOnline.Api.Docs;

/// <summary>Says of each shape, and of each field of it, what the code says of them.</summary>
internal sealed class ShapeDescription(CodeComments comments) : IOpenApiSchemaTransformer
{
    // how the generator marks a shape that the document keeps once, in a place of its own, and what is said beside a pointer to it
    private const string KeptOnce = "x-schema-id";
    private const string BesideThePointer = "x-ref-description";

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (comments.Of(context.JsonTypeInfo.Type) is { } shape) schema.Description = shape;
        if (context.JsonPropertyInfo?.AttributeProvider is PropertyInfo property && comments.Of(property) is { } field) SayOfTheField(schema, field);
        return Task.CompletedTask;
    }

    /// <summary>A shape kept once is everybody's: the words of one field don't take the place of its own.</summary>
    private static void SayOfTheField(OpenApiSchema schema, string field)
    {
        if (schema.Metadata is { } marks && marks.TryGetValue(KeptOnce, out var id) && id is string { Length: > 0 }) marks[BesideThePointer] = field;
        else schema.Description = field;
    }
}
