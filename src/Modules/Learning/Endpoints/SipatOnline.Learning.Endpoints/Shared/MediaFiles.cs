using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Captions;

namespace SipatOnline.Learning.Endpoints.Shared;

/// <summary>How the routes hand over the small files of a video: its subtitles and its picture.</summary>
public static class MediaFiles
{
    /// <summary>Says, on the page of the API, that the route gives subtitles.</summary>
    public static RouteHandlerBuilder HandsOverCaptions(this RouteHandlerBuilder route) => route.Produces<string>(StatusCodes.Status200OK, "text/vtt");

    /// <summary>The subtitles, kept by the browser for five minutes: a correction shows soon after it is made.</summary>
    public static Results<ContentHttpResult, ProblemHttpResult> Answer(this Result<CaptionFile> found, HttpContext context) => found.ToHttp(captions =>
    {
        context.Response.Headers.CacheControl = "private, max-age=300";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return TypedResults.Text(captions.Vtt, "text/vtt; charset=utf-8");
    });

    /// <summary>A picture whose address changes with it (<c>?v=</c>), so the browser keeps it; no wider than a cover is shown.</summary>
    public static LightPicture KeptPicture(this HttpContext context, byte[] data, string contentType)
    {
        context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return new LightPicture(data, contentType, LightPicture.CoverWidth);
    }
}
