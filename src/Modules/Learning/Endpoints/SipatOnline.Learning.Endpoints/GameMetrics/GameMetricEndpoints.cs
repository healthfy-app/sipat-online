using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.GameMetrics;

namespace SipatOnline.Learning.Endpoints.GameMetrics;

/// <summary>How the games go: for the company, each of its games with its questions; for the operation, the library in every company together.</summary>
public static class GameMetricEndpoints
{
    public static IEndpointRouteBuilder MapGameMetricEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/admin/learning/ranking/games", async (
            Guid? unitId, bool? unplaced, Guid? sectorId, IUseCase<ListGameMetricsQuery, IReadOnlyList<GameMetric>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListGameMetricsQuery(PeopleScope.Asked(unitId, unplaced), sectorId), cancellationToken))
                .ToHttp(games => TypedResults.Ok(games)))
            .RequirePlan(PlanFeature.Games)
            .RequireAuthorization("ManageCompany")
            .WithTags("Game ranking");

        endpoints.MapGet("/api/platform/catalog/modules/metrics", async (
            IUseCase<ListLibraryGameMetricsQuery, IReadOnlyList<LibraryGameMetric>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListLibraryGameMetricsQuery(), cancellationToken)).ToHttp(games => TypedResults.Ok(games)))
            .RequireAuthorization("ManagePlatform")
            .WithTags("Game ranking");

        return endpoints;
    }
}
