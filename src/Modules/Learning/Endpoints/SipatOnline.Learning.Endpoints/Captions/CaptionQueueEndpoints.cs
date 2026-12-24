using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Captions.Translations;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Endpoints.Captions;

/// <summary>The queue of the subtitles of the whole library, for the panel of the video library.</summary>
public static class CaptionQueueEndpoints
{
    public static IEndpointRouteBuilder MapCaptionQueueEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var captions = endpoints.MapGroup("/api/platform/catalog/captions")
            .WithTags("Video details")
            .RequireAuthorization("ManagePlatform");

        captions.MapGet("/progress", async (IUseCase<CaptionProgressQuery, VideoCaptionProgress> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new CaptionProgressQuery(), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("GetPlatformCaptionProgress");

        captions.MapGet("/videos", async (IUseCase<ListVideoCaptionsQuery, IReadOnlyList<VideoCaptionItem>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListVideoCaptionsQuery(), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("ListPlatformVideoCaptions");

        captions.MapPut("/paused", async (
            PauseCaptionsRequest request, IUseCase<PauseCaptionsCommand, VideoCaptionProgress> pause, CancellationToken cancellationToken) =>
            (await pause.HandleAsync(new PauseCaptionsCommand(request.Paused), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("PausePlatformCaptions");

        // "Traduzir legendas": every video with Portuguese subtitles and no translation yet goes to the queue
        captions.MapPost("/translate", async (
            TranslateCaptionsRequest request, IUseCase<TranslateMissingCaptionsCommand, MissingCaptionsAsked> translate, CancellationToken cancellationToken) =>
            (await translate.HandleAsync(new TranslateMissingCaptionsCommand(request.Language), cancellationToken)).ToHttp(TypedResults.Ok))
            .WithName("TranslatePlatformCaptions");

        return endpoints;
    }
}
