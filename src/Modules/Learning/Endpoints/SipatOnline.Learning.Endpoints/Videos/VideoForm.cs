using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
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
    public static async Task<Results<TSuccess, ProblemHttpResult>> ReadVideoFormAsync<TSuccess>(
        this HttpContext context, Func<VideoFile, string?, long, Task<Results<TSuccess, ProblemHttpResult>>> send, CancellationToken cancellationToken)
        where TSuccess : IResult
    {
        if (await context.FindFileAsync("video", cancellationToken) is not { } file) return ErrorResults.Problem(VideoErrors.FileRequired);
        var form = context.Request.Form;
        if (!long.TryParse(form["durationMilliseconds"], NumberStyles.None, CultureInfo.InvariantCulture, out var durationMilliseconds))
            return ErrorResults.Problem(VideoErrors.DurationRequired);
        await using var content = file.OpenReadStream();
        return await send(new VideoFile(content, file.ContentType, file.Length), form["title"], durationMilliseconds);
    }
}
