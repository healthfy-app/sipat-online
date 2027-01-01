using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Application.Videos.Trainings;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>The library of videos of the operation: what is in it, what joins it by form or by link, and the file of each.</summary>
public static class VideoLibraryEndpoints
{
    public static IEndpointRouteBuilder MapVideoLibraryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/videos", async (IUseCase<ListLibraryVideosQuery, IReadOnlyList<PlatformLibraryVideo>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListLibraryVideosQuery(), cancellationToken))
                .ToHttp(videos => TypedResults.Ok(videos.Select(PlatformLibraryVideoResponse.From).ToArray())))
            .WithName("ListPlatformLibraryVideos");

        catalog.MapGet("/videos/{videoId:guid}/trainings", async (
            Guid videoId, [AsParameters] ListRequest list, IUseCase<TrainingsWithVideoQuery, Page<UsingTraining>> trainings, CancellationToken cancellationToken) =>
            (await trainings.HandleAsync(new TrainingsWithVideoQuery(videoId, list.Asked()), cancellationToken)).ToHttp(page => TypedResults.Ok(page)))
            .WithName("ListTrainingsWithVideo");

        catalog.MapPost("/videos", (HttpContext context, IUseCase<UploadVideoCommand, PlatformCourseVideo> upload, CancellationToken cancellationToken) =>
            UploadAsync(context, null, upload, cancellationToken))
            .AcceptsVideoForm()
            .WithName("UploadPlatformLibraryVideo");

        // the same upload, and the video goes to the end of the training
        catalog.MapPost("/courses/{courseId:guid}/videos", (
            Guid courseId, HttpContext context, IUseCase<UploadVideoCommand, PlatformCourseVideo> upload, CancellationToken cancellationToken) =>
            UploadAsync(context, courseId, upload, cancellationToken))
            .AcceptsVideoForm()
            .WithName("UploadPlatformCourseVideo");

        catalog.MapPost("/videos/external", async (
            CreateExternalVideoRequest request, IUseCase<RegisterExternalVideoCommand, PlatformCourseVideo> register, CancellationToken cancellationToken) =>
            (await register.HandleAsync(
                new RegisterExternalVideoCommand(request.Provider, request.Url, request.Title, request.DurationMilliseconds), cancellationToken))
                .ToHttp(video => TypedResults.Created(VideoAddresses.Of(video.Id), PlatformCourseVideoResponse.From(video))))
            .WithName("CreatePlatformExternalVideo");

        // ?quality= offers the versions a participant gets; ?via=server: the player did not reach the storage (see VideoRelay)
        catalog.MapGet("/videos/{videoId:guid}/file", async (
            Guid videoId, string? quality, string? via, IUseCase<GetVideoFileQuery, VideoDelivery> file,
            CancellationToken cancellationToken) =>
            (await file.HandleAsync(new GetVideoFileQuery(videoId, quality, VideoRelay.Asked(via)), cancellationToken)).Answer())
            .HandsOverVideo()
            .WithName("StreamPlatformCourseVideo");

        catalog.MapDelete("/videos/{videoId:guid}", async (Guid videoId, IUseCase<DeleteVideoCommand, Done> delete, CancellationToken cancellationToken) =>
            (await delete.HandleAsync(new DeleteVideoCommand(videoId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("DeletePlatformVideo");

        return endpoints;
    }

    private static Task<Results<Created<PlatformCourseVideoResponse>, ProblemHttpResult>> UploadAsync(
        HttpContext context, Guid? courseId, IUseCase<UploadVideoCommand, PlatformCourseVideo> upload, CancellationToken cancellationToken) =>
        context.ReadVideoFormAsync(
            async (file, title, durationMilliseconds) =>
                (await upload.HandleAsync(new UploadVideoCommand(file, new NewVideoDetails(title, durationMilliseconds, courseId)), cancellationToken))
                    .ToHttp(VideoUploadAnswers.Created),
            cancellationToken);
}
