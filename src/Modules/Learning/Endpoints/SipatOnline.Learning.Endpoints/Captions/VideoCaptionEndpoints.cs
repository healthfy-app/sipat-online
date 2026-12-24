using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Captions.Translations;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.Captions;

/// <summary>The subtitles, the translations and the dub of one video. Every change answers with how they all stand now.</summary>
public static class VideoCaptionEndpoints
{
    private const long MaximumFileBytes = 1_048_576;

    public static IEndpointRouteBuilder MapVideoCaptionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var video = endpoints.MapGroup("/api/platform/catalog/videos/{videoId:guid}")
            .WithTags("Video details")
            .RequireAuthorization("ManagePlatform");
        MapCaptions(video);
        MapQueued(video);
        return endpoints;
    }

    private static void MapCaptions(RouteGroupBuilder video)
    {
        video.MapGet("/captions", async (Guid videoId, IUseCase<CaptionStateQuery, VideoCaptionState> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new CaptionStateQuery(videoId), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("GetPlatformVideoCaptionState");

        video.MapGet("/captions/{language}", async (
            Guid videoId, string language, HttpContext context, IUseCase<CaptionFileQuery, CaptionFile> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new CaptionFileQuery(videoId, language), cancellationToken)).Answer(context))
            .HandsOverCaptions()
            .WithName("GetPlatformVideoCaptions");

        // a corrected .vtt sent by the operation, in any language: shown as it is, and kept by the automatic translation
        video.MapPut("/captions/{language}", async (
            Guid videoId, string language, HttpContext context, IUseCase<UploadCaptionsCommand, VideoCaptionState> upload, CancellationToken cancellationToken) =>
            (await upload.HandleAsync(new UploadCaptionsCommand(videoId, language, context.Request.Body), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithMetadata(new RequestSizeLimitAttribute(MaximumFileBytes))
            .WithName("UploadPlatformVideoCaptions");

        video.MapPut("/captions/disabled", async (
            Guid videoId, DisableCaptionsRequest request, IUseCase<DisableCaptionsCommand, VideoCaptionState> disable, CancellationToken cancellationToken) =>
            (await disable.HandleAsync(new DisableCaptionsCommand(videoId, request.Disabled), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("DisablePlatformVideoCaptions");

        // the dubbed sound, for the operation to listen to; ?via=server: the player did not reach the storage (see VideoRelay)
        video.MapGet("/dubs/{language}", async (
            Guid videoId, string language, string? via, IUseCase<GetDubQuery, VideoDelivery> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetDubQuery(videoId, language, VideoRelay.Asked(via)), cancellationToken)).Answer())
            .HandsOverVideo(VideoRendition.DubEs)
            .WithName("GetPlatformVideoDub");
    }

    private static void MapQueued(RouteGroupBuilder video)
    {
        // "Legendar este vídeo": to the front of the queue (again, when it already has subtitles)
        video.MapPost("/captions", async (
            Guid videoId, IUseCase<RequestCaptionsCommand, VideoCaptionState> request, CancellationToken cancellationToken) =>
            (await request.HandleAsync(new RequestCaptionsCommand(videoId), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("RequestPlatformVideoCaptions");

        // "Traduzir para espanhol": the translation of this video to the queue (again, when it has one)
        video.MapPost("/captions/{language}/translate", async (
            Guid videoId, string language, IUseCase<TranslateCaptionsCommand, VideoCaptionState> translate, CancellationToken cancellationToken) =>
            (await translate.HandleAsync(new TranslateCaptionsCommand(videoId, language), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("TranslatePlatformVideoCaptions");

        // "Dublar em espanhol": the dub of this video to the queue (again, when it has one); spoken from its subtitles in that language
        video.MapPost("/dubs/{language}", async (
            Guid videoId, string language, DubRequest? request, IUseCase<RequestDubCommand, VideoCaptionState> dub, CancellationToken cancellationToken) =>
            (await dub.HandleAsync(new RequestDubCommand(videoId, language, request?.Voice), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("RequestPlatformVideoDub");

        // "Trocar para voz masculina": one person of the dub in another voice, and the dub to the queue again
        video.MapPut("/dubs/{language}/people/{person:int}", async (
            Guid videoId, string language, int person, PersonVoiceRequest request,
            IUseCase<RecastPersonCommand, VideoCaptionState> recast, CancellationToken cancellationToken) =>
            (await recast.HandleAsync(new RecastPersonCommand(videoId, language, person, request.Voice), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("RecastPlatformVideoDubPerson");

        // "Passar na frente": what this video waits for in the queue goes before everything else
        video.MapPost("/queue/front", async (
            Guid videoId, QueueFrontRequest request, IUseCase<PutInQueueFrontCommand, VideoCaptionState> put, CancellationToken cancellationToken) =>
            (await put.HandleAsync(new PutInQueueFrontCommand(videoId, request.Language, request.Dub), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("PutPlatformVideoInQueueFront");
    }
}
