using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.CompanyGames;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Endpoints.Games;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.CompanyGames;

/// <summary>
/// The games in the video editor of a company: the ones it may put in its trainings, and its own, which it makes, changes
/// and deletes and nobody else sees. The operation's are used as they are.
/// </summary>
public static class CompanyGameEndpoints
{
    public static IEndpointRouteBuilder MapCompanyGameEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var editor = endpoints.MapGroup("/api/admin/training-editor")
            .WithTags("Training editor")
            .RequireAuthorization("ManageUnits");

        editor.MapGet("/modules", async (
            IUseCase<ListCompanyGamesQuery, IReadOnlyList<LibraryGameModule>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListCompanyGamesQuery(), cancellationToken))
                .ToHttp(games => TypedResults.Ok(games.Select(GameModuleResponse.From).ToArray())))
            .WithName("ListTrainingEditorModules");

        editor.MapPost("/modules", async (
            SaveGameModuleRequest request, IUseCase<CreateCompanyGameCommand, GameModule> create, CancellationToken cancellationToken) =>
            (await create.HandleAsync(new CreateCompanyGameCommand(
                request.ToDefinition(), request.CountsForRanking ?? false, request.Level ?? GameDifficulty.Medium), cancellationToken))
                .ToHttp(Created))
            .WithName("CreateCompanyGame");

        editor.MapPut("/modules/{moduleId:guid}", async (
            Guid moduleId, SaveGameModuleRequest request, IUseCase<UpdateCompanyGameCommand, GameModule> update, CancellationToken cancellationToken) =>
            (await update.HandleAsync(
                new UpdateCompanyGameCommand(moduleId, request.ToDefinition(), request.CountsForRanking, request.Level), cancellationToken))
                .ToHttp(game => TypedResults.Ok(GameModuleResponse.From(game))))
            .WithName("UpdateCompanyGame");

        editor.MapDelete("/modules/{moduleId:guid}", async (
            Guid moduleId, IUseCase<DeleteCompanyGameCommand, Done> delete, CancellationToken cancellationToken) =>
            (await delete.HandleAsync(new DeleteCompanyGameCommand(moduleId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("DeleteCompanyGame");

        editor.MapPost("/modules/{moduleId:guid}/duplicate", async (
            Guid moduleId, IUseCase<DuplicateCompanyGameCommand, GameModule> duplicate, CancellationToken cancellationToken) =>
            (await duplicate.HandleAsync(new DuplicateCompanyGameCommand(moduleId), cancellationToken)).ToHttp(Created))
            .WithName("DuplicateCompanyGame");

        editor.MapPost("/game-images", async (
            HttpContext context, IUseCase<AddCompanyGameImageCommand, GameImage> add, CancellationToken cancellationToken) =>
            (await add.HandleAsync(new AddCompanyGameImageCommand(await context.ReadPictureAsync(cancellationToken)), cancellationToken))
                .ToHttp(image => TypedResults.Ok(GameImageResponse.From(image))))
            .AcceptsPictureForm()
            .WithName("UploadCompanyGameImage");

        return endpoints;
    }

    private static Created<GameModuleResponse> Created(GameModule game) =>
        TypedResults.Created($"/api/admin/training-editor/modules/{game.Id:D}", GameModuleResponse.From(game));
}
