using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.CompanyVideos.Uploads;
using SipatOnline.Learning.Application.Videos.Uploads;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.CompanyVideos;

/// <summary>
/// The uploads of a company straight to the bucket. They follow the operation's routes one by one, so the same upload queue
/// of the browser sends to either; each first checks the plan, the terms and the room of the company.
/// </summary>
public static class CompanyUploadEndpoints
{
    public static IEndpointRouteBuilder MapCompanyUploadEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var videos = endpoints.MapGroup("/api/admin/company-videos")
            .WithTags("Company videos")
            .RequireAuthorization("ManageUnits");

        videos.MapPost("/uploads", async (
            StartPlatformVideoUploadRequest request, IUseCase<StartCompanyVideoUploadCommand, DirectUploadStart> start, CancellationToken cancellationToken) =>
            (await start.HandleAsync(new StartCompanyVideoUploadCommand(request.ContentType, request.SizeBytes), cancellationToken))
                .ToHttp(VideoUploadAnswers.Opened))
            .WithName("StartCompanyVideoUpload");

        // a company's video joins its own list; it enters a training from the days or the editor, never from here
        videos.MapPost("/uploads/{videoId:guid}/complete", async (
            Guid videoId, CompletePlatformVideoUploadRequest request,
            IUseCase<CompleteCompanyVideoUploadCommand, PlatformCourseVideo> complete, CancellationToken cancellationToken) =>
            (await complete.HandleAsync(new CompleteCompanyVideoUploadCommand(videoId, request.Title, request.DurationMilliseconds), cancellationToken))
                .ToHttp(VideoUploadAnswers.Created))
            .WithName("CompleteCompanyVideoUpload");

        videos.MapPost("/uploads/chunked", async (
            StartPlatformVideoUploadRequest request, IUseCase<StartCompanyChunkedUploadCommand, ChunkedUploadOpening> start, CancellationToken cancellationToken) =>
            (await start.HandleAsync(new StartCompanyChunkedUploadCommand(request.ContentType, request.SizeBytes), cancellationToken))
                .ToHttp(VideoUploadAnswers.Opened))
            .WithName("StartCompanyChunkedVideoUpload");

        videos.MapPost("/uploads/{videoId:guid}/parts", async (
            Guid videoId, SignChunkedUploadPartsRequest request,
            IUseCase<SignCompanyUploadPartsCommand, IReadOnlyList<SignedUploadPart>> sign, CancellationToken cancellationToken) =>
            (await sign.HandleAsync(new SignCompanyUploadPartsCommand(videoId, request.UploadId, request.PartNumbers), cancellationToken))
                .ToHttp(VideoUploadAnswers.Signed))
            .WithName("SignCompanyChunkedVideoUploadParts");

        videos.MapPost("/uploads/{videoId:guid}/parts/list", async (
            Guid videoId, ChunkedUploadRequest request,
            IUseCase<ListCompanyUploadPartsQuery, IReadOnlyList<StoredUploadPart>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListCompanyUploadPartsQuery(videoId, request.UploadId), cancellationToken)).ToHttp(VideoUploadAnswers.Stored))
            .WithName("ListCompanyChunkedVideoUploadParts");

        videos.MapPost("/uploads/{videoId:guid}/finish", async (
            Guid videoId, ChunkedUploadRequest request, IUseCase<FinishCompanyUploadCommand, Done> finish, CancellationToken cancellationToken) =>
            (await finish.HandleAsync(new FinishCompanyUploadCommand(videoId, request.UploadId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("FinishCompanyChunkedVideoUpload");

        videos.MapPost("/uploads/{videoId:guid}/abort", async (
            Guid videoId, ChunkedUploadRequest request, IUseCase<AbortCompanyUploadCommand, Done> abort, CancellationToken cancellationToken) =>
            (await abort.HandleAsync(new AbortCompanyUploadCommand(videoId, request.UploadId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("AbortCompanyChunkedVideoUpload");

        return endpoints;
    }
}
