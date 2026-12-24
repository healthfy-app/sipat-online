using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Endpoints.Catalog;
using SipatOnline.Learning.Endpoints.Videos;

namespace SipatOnline.Learning.Endpoints.Games;

/// <summary>
/// Where the games are in a training of the catalog. The ones in the middle of a video belong to the training: the same
/// video elsewhere keeps its own.
/// </summary>
public static class GamePlacementEndpoints
{
    public static IEndpointRouteBuilder MapGamePlacementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapPut("/courses/{courseId:guid}/modules", async (
            Guid courseId, SetCourseModulesRequest request, IUseCase<PlaceCourseGamesCommand, PlatformCourse> place,
            CancellationToken cancellationToken) =>
            (await place.HandleAsync(new PlaceCourseGamesCommand(courseId, request.ToPlacements()), cancellationToken)).ToHttp(PlatformCourseResponse.Ok))
            .WithName("SetCourseModules");

        catalog.MapPut("/courses/{courseId:guid}/videos/{videoId:guid}/checkpoints", async (
            Guid courseId, Guid videoId, SetVideoCheckpointsRequest request, IUseCase<PlaceVideoCheckpointsCommand, PlatformCourseVideo> place,
            CancellationToken cancellationToken) =>
            (await place.HandleAsync(new PlaceVideoCheckpointsCommand(courseId, videoId, request.ToCheckpoints()), cancellationToken))
                .ToHttp(video => TypedResults.Ok(PlatformCourseVideoResponse.From(video))))
            .WithName("SetVideoCheckpoints");

        return endpoints;
    }
}
