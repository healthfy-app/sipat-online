using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Api.Endpoints;

/// <summary>Who a training is for: the units and sectors marked on it. The administrator and the operator (inside a company) share them; a coordinator marks only their units.</summary>
public static class TrainingAudienceEndpoints
{
    public static IEndpointRouteBuilder MapTrainingAudienceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin")
            .WithTags("Training audience")
            .RequireAuthorization("ManageUnits");

        group.MapGet("/sipats/{sipatId:guid}/audience", async (Guid sipatId, GetTrainingAudience reading, CancellationToken token) =>
        {
            var result = await reading.HandleAsync(sipatId, token);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .WithName("GetTrainingAudience");

        group.MapPut("/sipats/{sipatId:guid}/audience", async (
            Guid sipatId, TrainingAudienceRequest request, SaveTrainingAudience saving, AssignmentDelivery distribution,
            SipatOnline.BuildingBlocks.Application.ITenantContext tenantContext, CancellationToken token) =>
        {
            var result = await saving.HandleAsync(new AudienceChange(sipatId, request.Targets), token);
            if (!result.IsSuccess) return ToProblem(result.Error);
            // a live training follows its new audience at once: newcomers receive it, those left out who never opened it lose it
            if (tenantContext.CurrentTenantId is { IsEmpty: false } tenant)
                await distribution.AudienceChangedAsync(tenant.Value, sipatId, result.Value.Before, token);
            return Results.Ok(result.Value.Saved);
        })
        .RequirePlan(PlanFeature.Grid)
        .WithName("SaveTrainingAudience");

        // how many people an audience reaches, before it is saved
        group.MapPost("/registry/audience-count", async (TrainingAudienceRequest request, CountTrainingAudience counting, CancellationToken token) =>
        {
            var result = await counting.HandleAsync(new AudienceDraft(request.Targets), token);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .WithName("CountTrainingAudience");

        return endpoints;
    }

    private static IResult ToProblem(DomainError error) => RouteErrorStatuses.TrainingAudience.Problem(error);
}

public sealed record TrainingAudienceRequest(IReadOnlyList<SipatOnline.Learning.Application.AudienceTarget>? Targets);
