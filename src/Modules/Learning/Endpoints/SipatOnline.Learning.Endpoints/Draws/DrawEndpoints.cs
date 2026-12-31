using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Application.Draws.Live;
using SipatOnline.Learning.Application.Draws.Mine;
using SipatOnline.Learning.Application.Draws.Records;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Draws.Urns;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Endpoints.Draws;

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
        MapTrainings(draws);
        MapSchedule(draws);
        MapDraw(draws);
        MapRounds(draws);
        MapParticipant(endpoints);
        return endpoints;
    }

    /// <summary>What can be drawn: the trainings, and who a rule would put in the urn.</summary>
    private static void MapTrainings(RouteGroupBuilder draws)
    {
        draws.MapGet("/", async (IUseCase<DrawTrainingsQuery, IReadOnlyList<DrawTrainingRow>> list, CancellationToken cancellationToken) =>
                (await list.HandleAsync(new DrawTrainingsQuery(), cancellationToken)).ToHttp(rows => TypedResults.Ok(rows)))
            .WithName("ListDrawTrainings");

        draws.MapGet("/preview", async (Guid? sipatEventId, DrawRule? rule, DrawChances? chances, Guid? dayId,
                IUseCase<DrawPreviewQuery, DrawPreview> preview, CancellationToken cancellationToken) =>
                (await preview.HandleAsync(new DrawPreviewQuery(sipatEventId ?? Guid.Empty, rule ?? DrawRule.Completed, chances ?? DrawChances.One, dayId),
                    cancellationToken)).ToHttp(found => TypedResults.Ok(found)))
            .WithName("PreviewDraw");

        // who the numbers of the preview are, for the units chosen (none: the whole company)
        draws.MapGet("/preview/urn", async (Guid? sipatEventId, DrawRule? rule, DrawChances? chances, Guid? dayId, Guid[]? unitIds, [AsParameters] ListRequest list,
                IUseCase<UrnAheadQuery, Page<UrnPerson>> people, CancellationToken cancellationToken) =>
                (await people.HandleAsync(new UrnAheadQuery(sipatEventId ?? Guid.Empty, rule ?? DrawRule.Completed, chances ?? DrawChances.One, dayId, unitIds ?? [], list.Asked()),
                    cancellationToken)).ToHttp(page => TypedResults.Ok(page)))
            .WithName("ListDrawPreviewUrn");
    }

    /// <summary>The draws set ahead on the days of a training, each with its name, day, hour, rules and prizes; the platform draws them at the hour.</summary>
    private static void MapSchedule(RouteGroupBuilder draws)
    {
        draws.MapGet("/schedule", async (Guid? sipatEventId, IUseCase<ScheduledDrawsQuery, IReadOnlyList<DrawView>> list, CancellationToken cancellationToken) =>
                (await list.HandleAsync(new ScheduledDrawsQuery(sipatEventId ?? Guid.Empty), cancellationToken)).ToHttp(found => TypedResults.Ok(found)))
            .WithName("ListScheduledDraws");

        draws.MapPost("/schedule", async (SaveScheduledDrawCommand command, IUseCase<SaveScheduledDrawCommand, DrawView> save, CancellationToken cancellationToken) =>
                (await save.HandleAsync(command, cancellationToken)).ToHttp(saved => TypedResults.Ok(saved)))
            .WithName("SaveScheduledDraw");

        draws.MapDelete("/schedule/{drawId:guid}", async (Guid drawId, IUseCase<DeleteScheduledDrawCommand, Done> delete, CancellationToken cancellationToken) =>
                (await delete.HandleAsync(new DeleteScheduledDrawCommand(drawId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("DeleteScheduledDraw");
    }

    /// <summary>One draw: its screen, how it starts, its rounds, its record and the photos of its prizes.</summary>
    private static void MapDraw(RouteGroupBuilder draws)
    {
        // the draw's screen, by the server's clock: the countdown and, once published, the winners shown to every screen at the same moment
        draws.MapGet("/{drawId:guid}/live", async (Guid drawId, IUseCase<DrawLiveQuery, DrawLive> live, HttpContext context, CancellationToken cancellationToken) =>
                Live(await live.HandleAsync(new DrawLiveQuery(drawId), cancellationToken), context))
            .WithName("GetDrawLive");

        draws.MapPost("/", async (StartDrawCommand command, IUseCase<StartDrawCommand, DrawView> start, CancellationToken cancellationToken) =>
                (await start.HandleAsync(command, cancellationToken)).ToHttp(draw => TypedResults.Created($"/api/admin/draws/{draw.Id:D}", draw)))
            .WithName("StartDraw");

        draws.MapGet("/{drawId:guid}", async (Guid drawId, IUseCase<DrawQuery, DrawView> get, CancellationToken cancellationToken) =>
                (await get.HandleAsync(new DrawQuery(drawId), cancellationToken)).ToHttp(draw => TypedResults.Ok(draw)))
            .WithName("GetDraw");

        draws.MapGet("/{drawId:guid}/record", async (Guid drawId, IUseCase<DrawRecordQuery, DrawRecord> record, CancellationToken cancellationToken) =>
                (await record.HandleAsync(new DrawRecordQuery(drawId), cancellationToken)).ToHttp(found => TypedResults.Ok(found)))
            .WithName("GetDrawRecord");

        // who is in the urn: all of it, or who can still be drawn in a round
        draws.MapGet("/{drawId:guid}/urn", async (Guid drawId, int? round, [AsParameters] ListRequest list, IUseCase<DrawUrnQuery, Page<UrnPerson>> people,
                CancellationToken cancellationToken) =>
                (await people.HandleAsync(new DrawUrnQuery(drawId, round, list.Asked()), cancellationToken)).ToHttp(page => TypedResults.Ok(page)))
            .WithName("ListDrawUrn");

        draws.MapGet("/{drawId:guid}/prizes/{prize:int}/photo", async (Guid drawId, int prize, IUseCase<DrawPhotoQuery, DrawPhoto> photo,
                HttpContext context, CancellationToken cancellationToken) =>
                Photo(await photo.HandleAsync(new DrawPhotoQuery(drawId, prize), cancellationToken), context))
            .WithName("GetDrawPhoto");
    }

    /// <summary>The draw being run: a winner per round, until it is published or given up.</summary>
    private static void MapRounds(RouteGroupBuilder draws)
    {
        // the winner of a round, drawn on the server; absent=true: the one on the screen (personId) is not there, and someone else is drawn
        draws.MapPost("/{drawId:guid}/rounds/{round:int}/pick", async (Guid drawId, int round, bool? absent, Guid? personId,
                IUseCase<PickWinnerCommand, DrawView> pick, CancellationToken cancellationToken) =>
                (await pick.HandleAsync(new PickWinnerCommand(drawId, round, absent == true, personId), cancellationToken)).ToHttp(draw => TypedResults.Ok(draw)))
            .WithName("PickDrawWinner");

        draws.MapPost("/{drawId:guid}/rounds/{round:int}/skip", async (Guid drawId, int round,
                IUseCase<SkipRoundCommand, DrawView> skip, CancellationToken cancellationToken) =>
                (await skip.HandleAsync(new SkipRoundCommand(drawId, round), cancellationToken)).ToHttp(draw => TypedResults.Ok(draw)))
            .WithName("SkipDrawRound");

        draws.MapPost("/{drawId:guid}/publish", async (Guid drawId, IUseCase<PublishDrawCommand, DrawView> publish, CancellationToken cancellationToken) =>
                (await publish.HandleAsync(new PublishDrawCommand(drawId), cancellationToken)).ToHttp(draw => TypedResults.Ok(draw)))
            .WithName("PublishDraw");

        draws.MapPost("/{drawId:guid}/cancel", async (Guid drawId, IUseCase<CancelDrawCommand, Done> cancel, CancellationToken cancellationToken) =>
                (await cancel.HandleAsync(new CancelDrawCommand(drawId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("CancelDraw");
    }

    /// <summary>The participant's own: their draws, the screen of one and the photos of its prizes.</summary>
    private static void MapParticipant(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/learning/draws", async (IUseCase<MyDrawsQuery, IReadOnlyList<MyDraw>> mine, CancellationToken cancellationToken) =>
                (await mine.HandleAsync(new MyDrawsQuery(), cancellationToken)).ToHttp(cards => TypedResults.Ok(cards)))
            .WithTags("Prize draws")
            .RequireAuthorization("ParticipateInLearning")
            .WithName("ListMyDraws");

        // the same screen for every participant of the draw: all of them count down and see each winner together
        endpoints.MapGet("/api/learning/draws/{drawId:guid}/live", async (Guid drawId, IUseCase<MyDrawLiveQuery, DrawLive> live, HttpContext context,
                CancellationToken cancellationToken) =>
                Live(await live.HandleAsync(new MyDrawLiveQuery(drawId), cancellationToken), context))
            .WithTags("Prize draws")
            .RequireAuthorization("ParticipateInLearning")
            .WithName("GetMyDrawLive");

        endpoints.MapGet("/api/learning/draws/{drawId:guid}/prizes/{prize:int}/photo", async (Guid drawId, int prize,
                IUseCase<MyDrawPhotoQuery, DrawPhoto> photo, HttpContext context, CancellationToken cancellationToken) =>
                Photo(await photo.HandleAsync(new MyDrawPhotoQuery(drawId, prize), cancellationToken), context))
            .WithTags("Prize draws")
            .RequireAuthorization("ParticipateInLearning")
            .WithName("GetMyDrawPhoto");
    }

    /// <summary>The screen carries the server's clock of this instant: nothing on the way may keep it and hand it out later.</summary>
    private static Results<Ok<DrawLive>, ProblemHttpResult> Live(Result<DrawLive> found, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        return found.ToHttp(live => TypedResults.Ok(live));
    }

    /// <summary>A photo never changes once the draw starts, so the browser keeps it; WebP and no wider than shown, where the browser takes it.</summary>
    private static Results<LightPicture, ProblemHttpResult> Photo(Result<DrawPhoto> found, HttpContext context) => found.ToHttp(photo =>
    {
        context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return new LightPicture(photo.Data, photo.ContentType, 800);
    });
}
