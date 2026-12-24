using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Pictures;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>The name and the picture of a video, from its card. The picture shows there instead of a frame of the video itself.</summary>
public static class VideoDetailsEndpoints
{
    public static IEndpointRouteBuilder MapVideoDetailsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var video = endpoints.MapGroup("/api/platform/catalog/videos/{videoId:guid}")
            .WithTags("Video details")
            .RequireAuthorization("ManagePlatform");

        video.MapPut("/title", async (
            Guid videoId, RenameCompanyVideoRequest request, IUseCase<RenameVideoCommand, Done> rename, CancellationToken cancellationToken) =>
            (await rename.HandleAsync(new RenameVideoCommand(videoId, request.Title), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("RenamePlatformVideo");

        video.MapPut("/thumbnail", async (
            Guid videoId, HttpContext context, IUseCase<SetVideoPictureCommand, DateTimeOffset> set, CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetVideoPictureCommand(videoId, await context.ReadPictureAsync(cancellationToken)), cancellationToken))
                .ToHttp(at => VideoPictureAnswers.Changed(videoId, at)))
            .AcceptsPictureForm()
            .WithName("SetPlatformVideoThumbnail");

        video.MapDelete("/thumbnail", async (Guid videoId, IUseCase<RemoveVideoPictureCommand, Done> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveVideoPictureCommand(videoId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("RemovePlatformVideoThumbnail");

        video.MapGet("/thumbnail", async (
            Guid videoId, HttpContext context, IUseCase<GetVideoPictureQuery, VideoPicture> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetVideoPictureQuery(videoId), cancellationToken))
                .ToHttp(picture => context.KeptPicture(picture.Data, picture.ContentType)))
            .WithName("GetPlatformVideoThumbnail");

        return endpoints;
    }
}
