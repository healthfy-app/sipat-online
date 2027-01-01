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
        var company = endpoints.MapGroup("/api/admin/learning/ranking")
            .RequirePlan(PlanFeature.Games)
            .RequireAuthorization("ManageCompany")
            .WithTags("Game ranking");

        company.MapGet("/games", async (
            Guid? unitId, bool? unplaced, Guid? sectorId, IUseCase<ListGameMetricsQuery, IReadOnlyList<GameMetric>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListGameMetricsQuery(PeopleScope.Asked(unitId, unplaced), sectorId), cancellationToken))
                .ToHttp(games => TypedResults.Ok(games)));

        company.MapGet("/games/{gameId:guid}/people", async (
            Guid gameId, Guid? unitId, bool? unplaced, Guid? sectorId, [AsParameters] ListRequest list,
            IUseCase<ListGamePlayersQuery, Page<GamePlayer>> players, CancellationToken cancellationToken) =>
            (await players.HandleAsync(new ListGamePlayersQuery(gameId, PeopleScope.Asked(unitId, unplaced), sectorId, list.Asked()), cancellationToken))
                .ToHttp(page => TypedResults.Ok(page)));

        var library = endpoints.MapGroup("/api/platform/catalog/modules")
            .RequireAuthorization("ManagePlatform")
            .WithTags("Game ranking");

        library.MapGet("/metrics", async (
            IUseCase<ListLibraryGameMetricsQuery, IReadOnlyList<LibraryGameMetric>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListLibraryGameMetricsQuery(), cancellationToken)).ToHttp(games => TypedResults.Ok(games)));

        library.MapGet("/{moduleId:guid}/people", async (
            Guid moduleId, [AsParameters] ListRequest list, IUseCase<ListLibraryGamePlayersQuery, Page<LibraryGamePlayer>> players, CancellationToken cancellationToken) =>
            (await players.HandleAsync(new ListLibraryGamePlayersQuery(moduleId, list.Asked()), cancellationToken)).ToHttp(page => TypedResults.Ok(page)));

        return endpoints;
    }
}
