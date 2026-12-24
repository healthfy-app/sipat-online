using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.CompanyVideos.Uploads;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Shared;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.CompanyVideos;

/// <summary>
/// The videos a company sends itself (the plan with internal videos): private to it, inside the room it has. A coordinator
/// sends and uses them; what each one is (its name, its picture, its end) is the administration's.
/// </summary>
public static class CompanyVideoEndpoints
{
    public static IEndpointRouteBuilder MapCompanyVideoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var videos = endpoints.MapGroup("/api/admin/company-videos")
            .WithTags("Company videos")
            .RequireAuthorization("ManageUnits");
        MapSending(videos);
        MapChanging(videos);
        MapPictures(endpoints);

        // the operation sets how much room a company has (null puts the standard back)
        endpoints.MapPut("/api/platform/companies/{companyId:guid}/video-quota", async (
            Guid companyId, SetVideoQuotaRequest request, IUseCase<SetVideoQuotaCommand, long> set, CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetVideoQuotaCommand(companyId, request.Gigabytes), cancellationToken))
                .ToHttp(quotaBytes => TypedResults.Ok(new VideoQuotaResponse(quotaBytes))))
            .WithTags("Company videos")
            .RequireAuthorization("ManagePlatform")
            .WithName("SetCompanyVideoQuota");

        return endpoints;
    }

    private static void MapSending(RouteGroupBuilder videos)
    {
        videos.MapGet("/", async (IUseCase<ListCompanyVideosQuery, CompanyVideoLibrary> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListCompanyVideosQuery(), cancellationToken)).ToHttp(library => TypedResults.Ok(CompanyVideosResponse.From(library))))
            .WithName("ListCompanyVideos");

        // the company says, once, that what it sends is its own to use
        videos.MapPost("/terms", async (IUseCase<AcceptVideoTermsCommand, Done> accept, CancellationToken cancellationToken) =>
            (await accept.HandleAsync(new AcceptVideoTermsCommand(), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .RequireAuthorization("ManageCompany")
            .WithName("AcceptCompanyVideoTerms");

        videos.MapPost("/", (HttpContext context, IUseCase<UploadCompanyVideoCommand, PlatformCourseVideo> upload, CancellationToken cancellationToken) =>
            context.ReadVideoFormAsync(
                async (file, title, durationMilliseconds) =>
                    (await upload.HandleAsync(new UploadCompanyVideoCommand(file, title, durationMilliseconds), cancellationToken)).ToHttp(VideoUploadAnswers.Created),
                cancellationToken))
            .AcceptsVideoForm()
            .WithName("UploadCompanyVideo");

        videos.MapPost("/external", async (
            CreateExternalVideoRequest request, IUseCase<RegisterCompanyExternalVideoCommand, PlatformCourseVideo> register, CancellationToken cancellationToken) =>
            (await register.HandleAsync(
                new RegisterCompanyExternalVideoCommand(request.Provider, request.Url, request.Title, request.DurationMilliseconds), cancellationToken))
                .ToHttp(VideoUploadAnswers.Created))
            .WithName("CreateCompanyExternalVideo");
    }

    private static void MapChanging(RouteGroupBuilder videos)
    {
        videos.MapPut("/{videoId:guid}", async (
            Guid videoId, RenameCompanyVideoRequest request, IUseCase<RenameCompanyVideoCommand, Done> rename, CancellationToken cancellationToken) =>
            (await rename.HandleAsync(new RenameCompanyVideoCommand(videoId, request.Title), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .RequireAuthorization("ManageCompany")
            .WithName("RenameCompanyVideo");

        // a video still in a training, or already delivered to participants, stays: the refusal says where it is
        videos.MapDelete("/{videoId:guid}", async (Guid videoId, IUseCase<DeleteCompanyVideoCommand, Done> delete, CancellationToken cancellationToken) =>
            (await delete.HandleAsync(new DeleteCompanyVideoCommand(videoId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .RequireAuthorization("ManageCompany")
            .WithName("DeleteCompanyVideo");
    }

    private static void MapPictures(IEndpointRouteBuilder endpoints)
    {
        var video = endpoints.MapGroup("/api/admin/company-videos/{videoId:guid}")
            .WithTags("Video details")
            .RequireAuthorization("ManageCompany");

        video.MapPut("/thumbnail", async (
            Guid videoId, HttpContext context, IUseCase<SetCompanyVideoPictureCommand, DateTimeOffset> set, CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetCompanyVideoPictureCommand(videoId, await context.ReadPictureAsync(cancellationToken)), cancellationToken))
                .ToHttp(at => VideoPictureAnswers.Changed(videoId, at)))
            .AcceptsPictureForm()
            .WithName("SetCompanyVideoThumbnail");

        video.MapDelete("/thumbnail", async (Guid videoId, IUseCase<RemoveCompanyVideoPictureCommand, Done> remove, CancellationToken cancellationToken) =>
            (await remove.HandleAsync(new RemoveCompanyVideoPictureCommand(videoId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("RemoveCompanyVideoThumbnail");
    }
}
