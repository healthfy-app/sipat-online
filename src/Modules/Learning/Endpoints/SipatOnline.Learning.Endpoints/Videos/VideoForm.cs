using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>The multipart form a video comes in: the file, its name and how long it is.</summary>
internal static class VideoForm
{
    /// <summary>The largest file, with room for the rest of the form.</summary>
    private const long MaximumFormBytes = VideoUploadRules.MaximumSizeBytes + 1_048_576;

    public static RouteHandlerBuilder AcceptsVideoForm(this RouteHandlerBuilder route) => route
        .WithMetadata(new RequestSizeLimitAttribute(MaximumFormBytes))
        .WithMetadata(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MaximumFormBytes });

    /// <summary>Hands over what the form brings, or answers what is missing in it.</summary>
    public static async Task<IResult> ReadVideoFormAsync(
        this HttpContext context, Func<VideoFile, string?, long, Task<IResult>> send, CancellationToken cancellationToken)
    {
        if (await context.FindFileAsync("video", cancellationToken) is not { } file) return Missing("Selecione um arquivo de vídeo.");
        var form = context.Request.Form;
        if (!long.TryParse(form["durationMilliseconds"], NumberStyles.None, CultureInfo.InvariantCulture, out var durationMilliseconds))
            return Missing("Informe a duração do vídeo em milissegundos.");
        await using var content = file.OpenReadStream();
        return await send(new VideoFile(content, file.ContentType, file.Length), form["title"], durationMilliseconds);
    }

    private static IResult Missing(string title) => Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: title);
}
