using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.Videos.Pictures;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.CompanyVideos;

/// <summary>A video the company can use, its own or the operation's, the way its cards and its editor ask for it.</summary>
public static class UsableVideoEndpoints
{
    public static IEndpointRouteBuilder MapUsableVideoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var video = endpoints.MapGroup("/api/admin/training-editor/videos/{videoId:guid}")
            .WithTags("Training editor")
            .RequireAuthorization("ManageUnits");

        video.MapGet("/file", async (
            Guid videoId, string? quality, string? via, IUseCase<GetUsableVideoFileQuery, VideoDelivery> file,
            CancellationToken cancellationToken) =>
            (await file.HandleAsync(new GetUsableVideoFileQuery(videoId, quality, VideoRelay.Asked(via)), cancellationToken)).Answer())
            .HandsOverVideo()
            .WithName("StreamTrainingEditorVideo");

        video.MapGet("/thumbnail", async (
            Guid videoId, HttpContext context, IUseCase<GetUsableVideoPictureQuery, VideoPicture> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetUsableVideoPictureQuery(videoId), cancellationToken))
                .ToHttp(picture => context.KeptPicture(picture.Data, picture.ContentType)))
            .WithName("GetCompanyVideoThumbnail");

        return endpoints;
    }
}
