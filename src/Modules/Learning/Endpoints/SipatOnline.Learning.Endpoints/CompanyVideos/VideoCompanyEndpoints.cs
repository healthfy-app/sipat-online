using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.CompanyVideos;

/// <summary>The companies a video of the library is private to. One with none is everyone's.</summary>
public static class VideoCompanyEndpoints
{
    public static IEndpointRouteBuilder MapVideoCompanyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/video-companies", async (
            IUseCase<ListVideoCompaniesQuery, IReadOnlyList<VideoCompanies>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListVideoCompaniesQuery(), cancellationToken))
                .ToHttp(videos => TypedResults.Ok(videos.Select(VideoCompaniesResponse.From).ToArray())))
            .WithName("ListVideoCompanies");

        catalog.MapPut("/videos/companies", async (
            BulkVideoChangeRequest request, IUseCase<ChangeVideosCompaniesCommand, Done> change, CancellationToken cancellationToken) =>
            (await change.HandleAsync(new ChangeVideosCompaniesCommand(request.VideoIds, request.Add, request.Remove), cancellationToken))
                .ToHttp(_ => TypedResults.NoContent()))
            .WithName("ChangeVideosCompanies");

        return endpoints;
    }
}
