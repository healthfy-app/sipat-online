using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Programs.Weeks;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Endpoints.Programs;

/// <summary>A template (the operation's own training, of no company) is built on the same board of days as a company's.</summary>
public static class TemplateDaysEndpoints
{
    public static IEndpointRouteBuilder MapTemplateDaysEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var templates = endpoints.MapGroup("/api/platform/catalog/courses/{courseId:guid}/days")
            .WithTags("SIPAT plan")
            .RequireAuthorization("ManagePlatform");

        templates.MapGet("/", async (
                Guid courseId, IUseCase<TemplateDaysQuery, IReadOnlyList<ProgramDay>> get, CancellationToken token) =>
            (await get.HandleAsync(new TemplateDaysQuery(courseId), token)).ToHttp(days => TypedResults.Ok(days.ToDays())))
            .WithName("GetTemplateDays");

        templates.MapPut("/", async (
                Guid courseId, SaveSipatPlanRequest request,
                IUseCase<SaveTemplateDaysCommand, IReadOnlyList<ProgramDay>> save, CancellationToken token) =>
            (await save.HandleAsync(new SaveTemplateDaysCommand(courseId, request.Days.FromDays(), request.EndsOn, request.OpensByDay), token))
                .ToHttp(days => TypedResults.Ok(days.ToDays())))
            .WithName("SaveTemplateDays");

        // when a training can be taken (a template's, or a company's from the operation): the board shows it beside the start
        templates.MapGet("/limit", async (
                Guid courseId, IUseCase<TrainingScheduleQuery, TrainingSchedule> schedule, CancellationToken token) =>
            (await schedule.HandleAsync(new TrainingScheduleQuery(courseId), token)).ToHttp(limit => TypedResults.Ok(limit)))
            .WithName("GetTrainingLimit");

        return endpoints;
    }
}
