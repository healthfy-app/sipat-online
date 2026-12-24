using System.Reflection;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using SipatOnline.BuildingBlocks.Application.Pictures;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// A picture answered in WebP, and no wider than it is shown, to a browser that asks for WebP. What is stored never
/// changes: whoever does not ask for WebP (a download, a PDF) and any picture that does not convert get the original.
/// </summary>
public sealed class LightPicture(byte[] data, string contentType, int maximumWidth) : IResult, IEndpointMetadataProvider
{
    public const int CoverWidth = 1600;

    /// <summary>Says, on the page of the API, that the route gives a picture.</summary>
    public static void PopulateMetadata(MethodInfo method, EndpointBuilder builder) =>
        builder.Metadata.Add(new ProducesResponseTypeMetadata(StatusCodes.Status200OK, typeof(FileContentHttpResult), ["image/webp", "image/jpeg", "image/png"]));

    public async Task ExecuteAsync(HttpContext context)
    {
        context.Response.Headers.Append(HeaderNames.Vary, HeaderNames.Accept);
        var hash = Convert.ToHexStringLower(SHA256.HashData(data));
        byte[]? light = null;
        if (context.Request.Headers.Accept.ToString().Contains("image/webp", StringComparison.OrdinalIgnoreCase))
        {
            var pictures = context.RequestServices.GetRequiredService<ILightPictures>();
            (var settled, light) = await pictures.GetAsync(hash, data, maximumWidth, context.RequestAborted);
            // the original stood in for a conversion that was not ready: the browser must not keep it for good
            if (!settled) context.Response.Headers.CacheControl = "private, max-age=60";
        }

        var tag = new EntityTagHeaderValue(light is null ? $"\"{hash[..32]}\"" : $"\"{hash[..32]}-webp{maximumWidth}\"");
        await TypedResults.File(light ?? data, light is null ? contentType : "image/webp", entityTag: tag).ExecuteAsync(context);
    }
}
