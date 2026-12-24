using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Lessons;
using SipatOnline.Learning.Application.Videos.Pictures;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.Lessons;

/// <summary>The files of a lesson, for the participant it is assigned to: its video, picture, subtitles and dubbed sound.</summary>
public static class LessonMediaEndpoints
{
    public static IEndpointRouteBuilder MapLessonMediaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var lesson = endpoints.MapGroup("/api/learning/lessons/{lessonId:guid}")
            .RequireAuthorization("ParticipateInLearning")
            .WithTags("Learning activities")
            .WhenCompanyCloses(StillAnswers.NoOne);

        lesson.MapGet("/thumbnail", async (
                Guid lessonId,
                IUseCase<LessonThumbnailQuery, VideoPicture> getThumbnail,
                HttpContext context,
                CancellationToken cancellationToken) =>
            (await getThumbnail.HandleAsync(new LessonThumbnailQuery(lessonId), cancellationToken))
                .ToHttp(picture => context.KeptPicture(picture.Data, picture.ContentType)))
            .WithName("GetLessonThumbnail");

        lesson.MapGet("/captions/{language}", async (
                Guid lessonId,
                string language,
                IUseCase<LessonCaptionsQuery, CaptionFile> getCaptions,
                HttpContext context,
                CancellationToken cancellationToken) =>
            (await getCaptions.HandleAsync(new LessonCaptionsQuery(lessonId, language), cancellationToken)).Answer(context))
            .HandsOverCaptions()
            .WithName("GetLessonCaptions");

        // ?via=server: the player did not reach the storage (see VideoRelay)
        lesson.MapGet("/audio/{language}", async (
                Guid lessonId,
                string language,
                string? via,
                IUseCase<LessonAudioQuery, VideoDelivery> getAudio,
                CancellationToken cancellationToken) =>
            (await getAudio.HandleAsync(new LessonAudioQuery(lessonId, language, VideoRelay.Asked(via)), cancellationToken)).Answer())
            .HandsOverVideo(VideoRendition.DubEs)
            .WithName("GetLessonAudio");

        lesson.MapGet("/media", async (
                Guid lessonId,
                string? quality,
                string? via,
                IUseCase<LessonVideoQuery, VideoDelivery> getVideo,
                CancellationToken cancellationToken) =>
            (await getVideo.HandleAsync(new LessonVideoQuery(lessonId, quality, VideoRelay.Asked(via)), cancellationToken)).Answer())
            .HandsOverVideo();

        return endpoints;
    }
}
