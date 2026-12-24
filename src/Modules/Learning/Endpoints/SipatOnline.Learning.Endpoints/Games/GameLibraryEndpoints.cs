using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Endpoints.Games;

/// <summary>The operation's library of games. It sees the companies' own too, and whose each is.</summary>
public static class GameLibraryEndpoints
{
    public static IEndpointRouteBuilder MapGameLibraryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Platform course catalog")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/modules", async (
            IUseCase<ListGameModulesQuery, IReadOnlyList<LibraryGameModule>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListGameModulesQuery(), cancellationToken))
                .ToHttp(games => TypedResults.Ok(games.Select(GameModuleResponse.From).ToArray())))
            .WithName("ListGameModules");

        catalog.MapPost("/modules", async (
            SaveGameModuleRequest request, IUseCase<CreateGameModuleCommand, GameModule> create, CancellationToken cancellationToken) =>
            (await create.HandleAsync(new CreateGameModuleCommand(request.ToDefinition(),
                CountsForRanking: request.CountsForRanking ?? false, Difficulty: request.Level ?? GameDifficulty.Medium), cancellationToken))
                .ToHttp(game => TypedResults.Created($"/api/platform/catalog/modules/{game.Id:D}", GameModuleResponse.From(game))))
            .WithName("CreateGameModule");

        catalog.MapPut("/modules/{moduleId:guid}", async (
            Guid moduleId, SaveGameModuleRequest request, IUseCase<UpdateGameModuleCommand, GameModule> update, CancellationToken cancellationToken) =>
            (await update.HandleAsync(
                new UpdateGameModuleCommand(moduleId, request.ToDefinition(), request.CountsForRanking, request.Level), cancellationToken))
                .ToHttp(game => TypedResults.Ok(GameModuleResponse.From(game))))
            .WithName("UpdateGameModule");

        catalog.MapPut("/modules/ranking", async (
            SetGamesRankingRequest request, IUseCase<MarkGamesForRankingCommand, int> mark, CancellationToken cancellationToken) =>
            (await mark.HandleAsync(new MarkGamesForRankingCommand(request.Ids, request.Counts), cancellationToken))
                .ToHttp(changed => TypedResults.Ok(new GamesRankingResponse(changed))))
            .WithName("SetGamesRanking");

        catalog.MapDelete("/modules/{moduleId:guid}", async (
            Guid moduleId, IUseCase<DeleteGameModuleCommand, Done> delete, CancellationToken cancellationToken) =>
            (await delete.HandleAsync(new DeleteGameModuleCommand(moduleId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("DeleteGameModule");

        return endpoints;
    }
}
