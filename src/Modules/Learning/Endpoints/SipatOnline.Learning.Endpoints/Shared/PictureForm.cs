using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Shared;

/// <summary>The form a picture comes in: the cover of a training, or the picture of a video or of a game.</summary>
internal static class PictureForm
{
    /// <summary>The largest picture, with room for the rest of the form.</summary>
    private const long MaximumFormBytes = CoverImageRules.MaximumSizeBytes + 1_048_576;

    public static RouteHandlerBuilder AcceptsPictureForm(this RouteHandlerBuilder route) => route
        .WithMetadata(new RequestSizeLimitAttribute(MaximumFormBytes))
        .WithMetadata(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MaximumFormBytes });

    /// <summary>The file sent in this field; null when there is none, or when what was sent is not a form.</summary>
    public static async Task<IFormFile?> FindFileAsync(this HttpContext context, string field, CancellationToken cancellationToken) =>
        context.Request.HasFormContentType ? (await context.Request.ReadFormAsync(cancellationToken)).Files.GetFile(field) : null;

    /// <summary>The picture sent in the field "image"; null when there is none, or one too large to be read at all.</summary>
    public static async Task<byte[]?> ReadPictureAsync(this HttpContext context, CancellationToken cancellationToken)
    {
        if (await context.FindFileAsync("image", cancellationToken) is not { } file || !CoverImageRules.IsSizeValid(file.Length)) return null;
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }
}
