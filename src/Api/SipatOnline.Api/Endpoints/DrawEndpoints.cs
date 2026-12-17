using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Draws;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// The prize draw at the end of each training: who manages (the operation inside the company, an administrator, a
/// coordinator for their units) runs it; the participant sees theirs. Every rule is in the use cases.
/// </summary>
public static class DrawEndpoints
{
    public static IEndpointRouteBuilder MapDrawEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var draws = endpoints.MapGroup("/api/admin/draws")
            .WithTags("Prize draws")
            .RequireAuthorization("ManageUnits");

        draws.MapGet("/", async (IUseCase<DrawTrainingsQuery, IReadOnlyList<DrawTrainingRow>> list, CancellationToken cancellationToken) =>
                (await list.HandleAsync(new DrawTrainingsQuery(), cancellationToken)).ToHttp(rows => Results.Ok(rows)))
            .WithName("ListDrawTrainings");

        draws.MapGet("/preview", async (Guid sipatEventId, DrawRule? rule, DrawChances? chances,
                IUseCase<DrawPreviewQuery, DrawPreview> preview, CancellationToken cancellationToken) =>
                (await preview.HandleAsync(new DrawPreviewQuery(sipatEventId, rule ?? DrawRule.Completed, chances ?? DrawChances.One), cancellationToken))
                    .ToHttp(found => Results.Ok(found)))
            .WithName("PreviewDraw");

        draws.MapPost("/", async (StartDrawCommand command, IUseCase<StartDrawCommand, DrawView> start, CancellationToken cancellationToken) =>
                (await start.HandleAsync(command, cancellationToken)).ToHttp(draw => Results.Created($"/api/admin/draws/{draw.Id:D}", draw)))
            .WithName("StartDraw");

        draws.MapGet("/{drawId:guid}", async (Guid drawId, IUseCase<DrawQuery, DrawView> get, CancellationToken cancellationToken) =>
                (await get.HandleAsync(new DrawQuery(drawId), cancellationToken)).ToHttp(draw => Results.Ok(draw)))
            .WithName("GetDraw");

        // the winner of a round, drawn on the server; absent=true: the one just drawn is not there, and someone else is drawn
        draws.MapPost("/{drawId:guid}/rounds/{round:int}/pick", async (Guid drawId, int round, bool? absent,
                IUseCase<PickWinnerCommand, DrawView> pick, CancellationToken cancellationToken) =>
                (await pick.HandleAsync(new PickWinnerCommand(drawId, round, absent == true), cancellationToken)).ToHttp(draw => Results.Ok(draw)))
            .WithName("PickDrawWinner");

        draws.MapPost("/{drawId:guid}/rounds/{round:int}/skip", async (Guid drawId, int round,
                IUseCase<SkipRoundCommand, DrawView> skip, CancellationToken cancellationToken) =>
                (await skip.HandleAsync(new SkipRoundCommand(drawId, round), cancellationToken)).ToHttp(draw => Results.Ok(draw)))
            .WithName("SkipDrawRound");

        draws.MapPost("/{drawId:guid}/publish", async (Guid drawId, IUseCase<PublishDrawCommand, DrawView> publish, CancellationToken cancellationToken) =>
                (await publish.HandleAsync(new PublishDrawCommand(drawId), cancellationToken)).ToHttp(draw => Results.Ok(draw)))
            .WithName("PublishDraw");

        draws.MapPost("/{drawId:guid}/cancel", async (Guid drawId, IUseCase<CancelDrawCommand, bool> cancel, CancellationToken cancellationToken) =>
                (await cancel.HandleAsync(new CancelDrawCommand(drawId), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .WithName("CancelDraw");

        endpoints.MapGet("/api/learning/draws", async (IUseCase<MyDrawsQuery, IReadOnlyList<MyDraw>> mine, CancellationToken cancellationToken) =>
                (await mine.HandleAsync(new MyDrawsQuery(), cancellationToken)).ToHttp(cards => Results.Ok(cards)))
            .WithTags("Prize draws")
            .RequireAuthorization("ParticipateInLearning")
            .WithName("ListMyDraws");

        return endpoints;
    }
}
