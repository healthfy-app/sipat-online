using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Endpoints.Videos;

/// <summary>
/// The uploads that go straight from the browser to the bucket. In one go: start, PUT, complete. In parts: after a lost
/// connection or a reload the browser asks which parts are there and sends only the rest; then finish joins them, and
/// complete checks and registers the video.
/// </summary>
public static class VideoUploadEndpoints
{
    public static IEndpointRouteBuilder MapVideoUploadEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var videos = endpoints.MapGroup("/api/platform/catalog/videos")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        videos.MapPost("/uploads", async (
            StartPlatformVideoUploadRequest request, IUseCase<StartVideoUploadCommand, DirectUploadStart> start, CancellationToken cancellationToken) =>
            (await start.HandleAsync(new StartVideoUploadCommand(request.ContentType, request.SizeBytes), cancellationToken))
                .ToHttp(VideoUploadAnswers.Opened))
            .WithName("StartPlatformVideoUpload");

        videos.MapPost("/uploads/{videoId:guid}/complete", async (
            Guid videoId, CompletePlatformVideoUploadRequest request,
            IUseCase<CompleteVideoUploadCommand, PlatformCourseVideo> complete, CancellationToken cancellationToken) =>
            (await complete.HandleAsync(
                new CompleteVideoUploadCommand(videoId, new NewVideoDetails(request.Title, request.DurationMilliseconds, request.CourseId)), cancellationToken))
                .ToHttp(VideoUploadAnswers.Created))
            .WithName("CompletePlatformVideoUpload");

        videos.MapPost("/uploads/chunked", async (
            StartPlatformVideoUploadRequest request, IUseCase<StartChunkedVideoUploadCommand, ChunkedUploadOpening> start, CancellationToken cancellationToken) =>
            (await start.HandleAsync(
                new StartChunkedVideoUploadCommand(request.ContentType, request.SizeBytes, request.Title, request.DurationMilliseconds), cancellationToken))
                .ToHttp(VideoUploadAnswers.Opened))
            .WithName("StartPlatformChunkedVideoUpload");

        videos.MapPost("/uploads/{videoId:guid}/parts", async (
            Guid videoId, SignChunkedUploadPartsRequest request,
            IUseCase<SignUploadPartsCommand, IReadOnlyList<SignedUploadPart>> sign, CancellationToken cancellationToken) =>
            (await sign.HandleAsync(new SignUploadPartsCommand(videoId, request.UploadId, request.PartNumbers), cancellationToken))
                .ToHttp(VideoUploadAnswers.Signed))
            .WithName("SignPlatformChunkedVideoUploadParts");

        videos.MapPost("/uploads/{videoId:guid}/parts/list", async (
            Guid videoId, ChunkedUploadRequest request,
            IUseCase<ListUploadPartsQuery, IReadOnlyList<StoredUploadPart>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListUploadPartsQuery(videoId, request.UploadId), cancellationToken)).ToHttp(VideoUploadAnswers.Stored))
            .WithName("ListPlatformChunkedVideoUploadParts");

        videos.MapPost("/uploads/{videoId:guid}/finish", async (
            Guid videoId, ChunkedUploadRequest request, IUseCase<FinishChunkedUploadCommand, Done> finish, CancellationToken cancellationToken) =>
            (await finish.HandleAsync(new FinishChunkedUploadCommand(videoId, request.UploadId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("FinishPlatformChunkedVideoUpload");

        videos.MapPost("/uploads/{videoId:guid}/abort", async (
            Guid videoId, ChunkedUploadRequest request, IUseCase<AbortChunkedUploadCommand, Done> abort, CancellationToken cancellationToken) =>
            (await abort.HandleAsync(new AbortChunkedUploadCommand(videoId, request.UploadId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("AbortPlatformChunkedVideoUpload");

        return endpoints;
    }
}
