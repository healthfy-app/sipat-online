using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>The form the picture of a video comes in.</summary>
internal static class VideoPictureForm
{
    /// <summary>The largest picture, with room for the rest of the form.</summary>
    private const long MaximumFormBytes = CoverImageRules.MaximumSizeBytes + 1_048_576;

    public static RouteHandlerBuilder AcceptsPictureForm(this RouteHandlerBuilder route) => route
        .WithMetadata(new RequestSizeLimitAttribute(MaximumFormBytes))
        .WithMetadata(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MaximumFormBytes });

    /// <summary>The picture; null when there is none, or one too large to be read at all.</summary>
    public static async Task<byte[]?> ReadPictureAsync(this HttpContext context, CancellationToken cancellationToken)
    {
        var form = await context.Request.ReadFormAsync(cancellationToken);
        if (form.Files.GetFile("image") is not { } file || !CoverImageRules.IsSizeValid(file.Length)) return null;
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }

    /// <summary>Where the picture just changed is.</summary>
    public static IResult Changed(Guid videoId, DateTimeOffset at) => Results.Ok(new { thumbnailUrl = VideoAddresses.Picture(videoId, at) });
}
