using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Programs.Launching;
using SipatOnline.Learning.Application.Programs.Ready;
using SipatOnline.Learning.Application.Programs.Weeks;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Endpoints.Programs;

/// <summary>
/// The days of a training and the way it goes live. The administrator, the operator (inside a company) and, in what is
/// only of their units, the coordinator share them.
/// </summary>
public static class SipatPlanEndpoints
{
    public static IEndpointRouteBuilder MapSipatPlanEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin")
            .WithTags("SIPAT plan")
            .RequireAuthorization("ManageUnits");
        MapDays(group);
        MapReady(group);
        MapTraining(group);
        return endpoints;
    }

    /// <summary>The days of each training, read and saved whole.</summary>
    private static void MapDays(RouteGroupBuilder group)
    {
        group.MapGet("/sipat-plans", async (
                IUseCase<ListProgramSummariesQuery, IReadOnlyList<SipatPlanSummary>> list, CancellationToken token) =>
            (await list.HandleAsync(new ListProgramSummariesQuery(), token)).ToHttp(plans => TypedResults.Ok(plans)))
            .WithName("ListSipatPlans");

        group.MapGet("/sipats/{sipatId:guid}/plan", async (
                Guid sipatId, IUseCase<ProgramQuery, IReadOnlyList<ProgramDay>> get, CancellationToken token) =>
            (await get.HandleAsync(new ProgramQuery(sipatId), token)).ToHttp(days => TypedResults.Ok(days.ToDays())))
            .WithName("GetSipatPlan");

        group.MapPut("/sipats/{sipatId:guid}/plan", async (
                Guid sipatId, SaveSipatPlanRequest request,
                IUseCase<SaveProgramCommand, IReadOnlyList<ProgramDay>> save, CancellationToken token) =>
            (await save.HandleAsync(new SaveProgramCommand(sipatId, request.Days.FromDays(), request.EndsOn, KeepLimit: request.SetLimit != true, request.OpensByDay), token))
                .ToHttp(days => TypedResults.Ok(days.ToDays())))
            .RequirePlan(PlanFeature.Grid)
            .WithName("SaveSipatPlan");
    }

    /// <summary>On every plan: the trainings of the operation to see and to take.</summary>
    private static void MapReady(RouteGroupBuilder group)
    {
        group.MapGet("/sipats/ready", async (
                IUseCase<ReadyTrainingsQuery, IReadOnlyList<ReadyTraining>> list, CancellationToken token) =>
            (await list.HandleAsync(new ReadyTrainingsQuery(), token)).ToHttp(ready => TypedResults.Ok(ready.Select(ReadyTrainingDto.From))))
            .RequireAuthorization("ManageCompany")
            .WithName("ListReadyTrainings");

        // and one of them taken, whole, with its first day; it is published at once, for the whole company
        group.MapPost("/sipats/from-ready", async (
                TakeReadyTrainingRequest request, IUseCase<CreateTrainingFromReadyCommand, Guid> create, CancellationToken token) =>
            (await create.HandleAsync(new CreateTrainingFromReadyCommand(request.CourseId, request.StartsOn,
                    request.WeekdaysOnly ?? true, request.EndsOn, request.OpensByDay), token))
                .ToHttp(id => TypedResults.Created($"/api/admin/sipats/{id:D}", new TakenTrainingResponse(id))))
            .RequireAuthorization("ManageCompany")
            .WithName("CreateSipatFromReady");
    }

    /// <summary>What is done with a whole training: given up, opened in the video editor, filled from another one, launched.</summary>
    private static void MapTraining(RouteGroupBuilder group)
    {
        // a training never delivered can go; one that was published stays in the history
        group.MapDelete("/sipats/{sipatId:guid}", async (
                Guid sipatId, IUseCase<DeleteProgramCommand, Done> delete, CancellationToken token) =>
            (await delete.HandleAsync(new DeleteProgramCommand(sipatId), token)).ToHttp(_ => TypedResults.NoContent()))
            .RequirePlan(PlanFeature.Grid)
            .WithName("DeleteSipat");

        // the week in the video editor: a copy training of this SIPAT whose Títulos are its days (made once, then kept in step)
        group.MapPost("/sipats/{sipatId:guid}/week", async (
                Guid sipatId, IUseCase<OpenProgramWeekCommand, Guid> open, CancellationToken token) =>
            (await open.HandleAsync(new OpenProgramWeekCommand(sipatId), token)).ToHttp(courseId => TypedResults.Ok(new OpenedWeekResponse(courseId))))
            .WithName("OpenSipatWeek");

        group.MapPost("/sipats/{sipatId:guid}/plan/copy-from/{sourceId:guid}", async (
                Guid sipatId, Guid sourceId,
                IUseCase<CopyProgramCommand, IReadOnlyList<ProgramDay>> copy, CancellationToken token) =>
            (await copy.HandleAsync(new CopyProgramCommand(sipatId, sourceId), token)).ToHttp(days => TypedResults.Ok(days.ToDays())))
            .RequirePlan(PlanFeature.Grid)
            .WithName("CopySipatPlan");

        group.MapPost("/sipats/{sipatId:guid}/plan/launch", async (
                Guid sipatId, IUseCase<LaunchProgramCommand, ProgramApplication> launch, CancellationToken token) =>
            (await launch.HandleAsync(new LaunchProgramCommand(sipatId), token)).ToHttp(launched => TypedResults.Ok(new
            {
                days = launched.Days,
                created = launched.Created,
                updated = launched.Updated,
                kept = launched.Kept,
                over = launched.Over
            })))
            .RequirePlan(PlanFeature.Grid)
            .WithName("LaunchSipat");
    }
}
