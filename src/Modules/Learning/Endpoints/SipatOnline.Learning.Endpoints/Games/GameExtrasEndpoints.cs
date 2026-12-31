using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Endpoints.Shared;

namespace SipatOnline.Learning.Endpoints.Games;

/// <summary>
/// What a game carries besides its content: the assuntos it is filed under (the videos' list) and a picture sent from the
/// computer. The picture is read by whoever plays the game, so any signed-in person can load it.
/// </summary>
public static class GameExtrasEndpoints
{
    public static IEndpointRouteBuilder MapGameExtrasEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var catalog = endpoints.MapGroup("/api/platform/catalog")
            .WithTags("Game extras")
            .RequireAuthorization("ManagePlatform");

        catalog.MapGet("/game-subjects", async (
            IUseCase<ListGameSubjectsQuery, IReadOnlyList<GameSubjects>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListGameSubjectsQuery(), cancellationToken))
                .ToHttp(games => TypedResults.Ok(games.Select(GameSubjectsResponse.From).ToArray())))
            .WithName("ListGameSubjects");

        catalog.MapPut("/modules/{moduleId:guid}/subjects", async (
            Guid moduleId, SetGameSubjectsRequest request, IUseCase<SetGameSubjectsCommand, GameSubjects> set, CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetGameSubjectsCommand(moduleId, request.SubjectIds), cancellationToken))
                .ToHttp(game => TypedResults.Ok(GameSubjectsResponse.From(game))))
            .WithName("SetGameSubjects");

        catalog.MapGet("/modules/{moduleId:guid}/trainings", async (
            Guid moduleId, [AsParameters] ListRequest list, IUseCase<TrainingsWithGameQuery, Page<UsingTraining>> trainings, CancellationToken cancellationToken) =>
            (await trainings.HandleAsync(new TrainingsWithGameQuery(moduleId, list.Asked()), cancellationToken)).ToHttp(page => TypedResults.Ok(page)))
            .WithName("ListTrainingsWithGame");

        catalog.MapPost("/game-images", async (HttpContext context, IUseCase<AddGameImageCommand, GameImage> add, CancellationToken cancellationToken) =>
            (await add.HandleAsync(new AddGameImageCommand(await context.ReadPictureAsync(cancellationToken)), cancellationToken))
                .ToHttp(image => TypedResults.Ok(GameImageResponse.From(image))))
            .AcceptsPictureForm()
            .WithName("UploadGameImage");

        endpoints.MapGet("/api/game-images/{imageId:guid}", async (
            Guid imageId, HttpContext context, IUseCase<GetGameImageQuery, GameImage> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetGameImageQuery(imageId), cancellationToken))
                .ToHttp(image => context.KeptPicture(image.Data, image.ContentType)))
            .WithTags("Game extras")
            .RequireAuthorization()
            .WithName("GetGameImage");

        return endpoints;
    }
}
