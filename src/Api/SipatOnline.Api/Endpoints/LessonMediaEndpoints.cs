using SipatOnline.Learning.Infrastructure.Captions;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Api.Endpoints;

/// <summary>The video file of a lesson, for the participant it is assigned to.</summary>
public static class LessonMediaEndpoints
{
    public static IEndpointRouteBuilder MapLessonMediaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var learning = endpoints.MapGroup("/api/learning")
            .RequireAuthorization("ParticipateInLearning")
            .WithTags("Learning activities");

        // the picture of the lesson's video, as the library shows it: only for the participant the lesson is assigned to
        learning.MapGet("/lessons/{lessonId:guid}/thumbnail", async (
                Guid lessonId,
                LessonMediaAccessService access,
                HttpContext context,
                CancellationToken cancellationToken) =>
            {
                var result = await access.ThumbnailAsync(lessonId, cancellationToken);
                if (!result.IsSuccess)
                {
                    return ToProblem(result.Error);
                }

                var picture = result.Value;
                // the address changes with the picture (?v=), so it can be kept
                context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
                context.Response.Headers.XContentTypeOptions = "nosniff";
                return new LightPicture(picture.Data, picture.ContentType, LightPicture.CoverWidth);
            })
            .WithName("GetLessonThumbnail");

        // the subtitles of the lesson's video in one language, for the participant it is assigned to
        learning.MapGet("/lessons/{lessonId:guid}/captions/{language}", async (
                Guid lessonId,
                string language,
                LessonMediaAccessService access,
                SipatOnline.Learning.Infrastructure.Captions.VideoCaptionProcessor captions,
                HttpContext context,
                CancellationToken cancellationToken) =>
            {
                var result = await access.AuthorizeAsync(lessonId, cancellationToken);
                return result.IsSuccess
                    ? await PlatformCourseCatalogEndpoints.CaptionFileAsync(captions, context, result.Value.VideoId, language, cancellationToken)
                    : ToProblem(result.Error);
            })
            .WithName("GetLessonCaptions");

        // the dubbed sound of the lesson's video in one language, for the participant it is assigned to
        learning.MapGet("/lessons/{lessonId:guid}/audio/{language}", async (
                Guid lessonId,
                string language,
                LessonMediaAccessService access,
                SipatOnline.Learning.Infrastructure.Captions.VideoDubProcessor dubs,
                IPlatformCourseVideoStorage storage,
                CancellationToken cancellationToken) =>
            {
                if (SipatOnline.Infrastructure.Learning.PlatformVideoDubEntity.RenditionOf(language) is not { } rendition)
                {
                    return Results.NotFound();
                }

                var result = await access.AuthorizeAsync(lessonId, cancellationToken);
                if (!result.IsSuccess)
                {
                    return ToProblem(result.Error);
                }

                if (!await dubs.HasAsync(result.Value.VideoId, language, cancellationToken))
                {
                    return Results.NotFound();
                }

                var link = await storage.GetPlaybackUrlAsync(result.Value.VideoId, rendition, TimeSpan.FromMinutes(30), cancellationToken);
                return link is not null
                    ? Results.Redirect(link.AbsoluteUri)
                    : VideoRelay.Serve(storage, result.Value.VideoId, rendition, "audio/mp4", asked: false);
            })
            .WithName("GetLessonAudio");

        learning.MapGet("/lessons/{lessonId:guid}/media", async (
                Guid lessonId,
                string? quality,
                string? via,
                LessonMediaAccessService access,
                IPlatformCourseVideoStorage storage,
                CancellationToken cancellationToken) =>
            {
                var rendition = VideoRenditions.FromQuality(quality);
                if (rendition is null)
                {
                    return Results.NotFound();
                }

                var result = await access.AuthorizeAsync(lessonId, cancellationToken);
                if (!result.IsSuccess)
                {
                    return ToProblem(result.Error);
                }

                var media = result.Value;
                if ((rendition == VideoRendition.Sd480 && !media.HasSd480) ||
                    (rendition == VideoRendition.Fhd1080 && !media.HasFhd1080))
                {
                    return Results.NotFound();
                }

                // ?via=server: the player did not reach the storage (a blocked or filtered network), so the same file,
                // after the same checks, comes through the API instead of a link
                var throughServer = VideoRelay.Asked(via);
                if (!throughServer)
                {
                    var signedUrl = await storage.GetPlaybackUrlAsync(
                        media.VideoId, rendition.Value, TimeSpan.FromMinutes(10), cancellationToken);
                    if (signedUrl is not null)
                    {
                        return Results.Redirect(signedUrl.AbsoluteUri);
                    }
                }

                return VideoRelay.Serve(storage, media.VideoId, rendition.Value, media.ContentType, throughServer);
            });
        return endpoints;
    }

    private static IResult ToProblem(DomainError error) =>
        Results.Problem(
            statusCode: error.Code switch
            {
                "learning.forbidden" => StatusCodes.Status403Forbidden,
                "learning.lesson_not_found" => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status400BadRequest
            },
            title: error.Code,
            detail: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}
