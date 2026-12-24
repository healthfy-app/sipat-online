using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Endpoints.SipatEvents;

/// <summary>The company's trainings: the list, one of them, a new one, its name and dates, and putting it out, off and back.</summary>
public static class SipatEventEndpoints
{
    public static IEndpointRouteBuilder MapSipatEventEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/sipats")
            .WithTags("SIPAT events")
            .RequireAuthorization("ManageUnits");

        group.MapGet("/", async (
                int? offset,
                int? limit,
                IUseCase<ListSipatEventsRequest, Page<SipatEvent>> listTrainings,
                CancellationToken cancellationToken) =>
            (await listTrainings.HandleAsync(new ListSipatEventsRequest(offset ?? 0, limit ?? 50), cancellationToken))
                .ToHttp(page => Results.Ok(new SipatEventListResponse(
                    page.Offset,
                    page.Limit,
                    page.TotalCount,
                    page.Items.Select(ToResponse).ToArray()))))
            .WithName("ListSipatEvents");

        group.MapGet("/{sipatEventId:guid}", async (
                Guid sipatEventId,
                IUseCase<GetSipatEventQuery, SipatEvent> getTraining,
                CancellationToken cancellationToken) =>
            (await getTraining.HandleAsync(new GetSipatEventQuery(sipatEventId), cancellationToken))
                .ToHttp(training => Results.Ok(ToResponse(training))))
            .WithName("GetSipatEvent");

        group.MapPost("/", async (
                SipatEventDataRequest request,
                IUseCase<SipatEventDataRequest, SipatEvent> createTraining,
                CancellationToken cancellationToken) =>
            (await createTraining.HandleAsync(request, cancellationToken))
                .ToHttp(training => Results.Created($"/api/admin/sipats/{training.Id:D}", ToResponse(training))))
            // a plan that does not build its own sees the operation's, and takes one ready (CreateSipatFromReady)
            .RequirePlan(PlanFeature.Grid)
            .WithName("CreateSipatEvent");

        group.MapPut("/{sipatEventId:guid}", async (
                Guid sipatEventId,
                SipatEventDataRequest request,
                IUseCase<UpdateSipatEventCommand, SipatEvent> updateTraining,
                CancellationToken cancellationToken) =>
            (await updateTraining.HandleAsync(new UpdateSipatEventCommand(sipatEventId, request), cancellationToken))
                .ToHttp(training => Results.Ok(ToResponse(training))))
            .RequirePlan(PlanFeature.Grid)
            .WithName("UpdateSipatEvent");

        group.MapPost("/{sipatEventId:guid}/publish", async (
                Guid sipatEventId,
                IUseCase<PublishSipatEventCommand, SipatEvent> publishTraining,
                CancellationToken cancellationToken) =>
            (await publishTraining.HandleAsync(new PublishSipatEventCommand(sipatEventId), cancellationToken))
                .ToHttp(training => Results.Ok(ToResponse(training))))
            .RequirePlan(PlanFeature.Grid)
            .RequireAuthorization("ManageCompany")
            .WithName("PublishSipatEvent");

        group.MapPost("/{sipatEventId:guid}/cancel", async (
                Guid sipatEventId,
                IUseCase<CancelSipatEventCommand, SipatEvent> cancelTraining,
                CancellationToken cancellationToken) =>
            (await cancelTraining.HandleAsync(new CancelSipatEventCommand(sipatEventId), cancellationToken))
                .ToHttp(training => Results.Ok(ToResponse(training))))
            .RequirePlan(PlanFeature.Grid)
            .WithName("CancelSipatEvent");

        group.MapPost("/{sipatEventId:guid}/reactivate", async (
                Guid sipatEventId,
                IUseCase<ReactivateSipatEventCommand, SipatEvent> reactivateTraining,
                CancellationToken cancellationToken) =>
            (await reactivateTraining.HandleAsync(new ReactivateSipatEventCommand(sipatEventId), cancellationToken))
                .ToHttp(training => Results.Ok(ToResponse(training))))
            .RequirePlan(PlanFeature.Grid)
            .WithName("ReactivateSipatEvent");

        return endpoints;
    }

    private static SipatEventResponse ToResponse(SipatEvent sipatEvent) =>
        new(
            sipatEvent.Id,
            sipatEvent.TenantId.Value,
            sipatEvent.Title.Value,
            sipatEvent.Description,
            sipatEvent.StartsAt,
            sipatEvent.EndsAt,
            sipatEvent.Status.ToString(),
            sipatEvent.CreatedAt);
}
