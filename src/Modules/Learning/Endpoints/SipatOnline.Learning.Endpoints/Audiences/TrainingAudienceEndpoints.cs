using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Endpoints.Audiences;

/// <summary>
/// Who a training is for: the units and sectors marked on it. The administrator and the operator (inside a company)
/// share them; a coordinator marks only their units.
/// </summary>
public static class TrainingAudienceEndpoints
{
    public static IEndpointRouteBuilder MapTrainingAudienceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin")
            .WithTags("Training audience")
            .RequireAuthorization("ManageUnits");

        group.MapGet("/sipats/{sipatId:guid}/audience", async (
                Guid sipatId, IUseCase<TrainingAudienceQuery, AudienceView> getAudience, CancellationToken cancellationToken) =>
            (await getAudience.HandleAsync(new TrainingAudienceQuery(sipatId), cancellationToken)).ToHttp(audience => TypedResults.Ok(audience)))
            .WithName("GetTrainingAudience");

        group.MapPut("/sipats/{sipatId:guid}/audience", async (
                Guid sipatId,
                TrainingAudienceRequest request,
                IUseCase<SaveTrainingAudienceCommand, AudienceView> saveAudience,
                CancellationToken cancellationToken) =>
            (await saveAudience.HandleAsync(new SaveTrainingAudienceCommand(sipatId, request.Targets), cancellationToken))
                .ToHttp(audience => TypedResults.Ok(audience)))
            .RequirePlan(PlanFeature.Grid)
            .WithName("SaveTrainingAudience");

        // how many people an audience reaches, before it is saved
        group.MapPost("/registry/audience-count", async (
                TrainingAudienceRequest request, IUseCase<AudienceCountQuery, AudienceCount> countAudience, CancellationToken cancellationToken) =>
            (await countAudience.HandleAsync(new AudienceCountQuery(request.Targets), cancellationToken)).ToHttp(count => TypedResults.Ok(count)))
            .WithName("CountTrainingAudience");

        // and who they are, or who it leaves out only for having no unit or no sector
        group.MapPost("/registry/audience-people", async (
                TrainingAudienceRequest request,
                bool? leftOut,
                [AsParameters] ListRequest list,
                IUseCase<AudiencePeopleQuery, Page<PersonInPlace>> listPeople,
                CancellationToken cancellationToken) =>
            (await listPeople.HandleAsync(new AudiencePeopleQuery(request.Targets, leftOut ?? false, list.Asked()), cancellationToken)).ToHttp(people => TypedResults.Ok(people)))
            .WithName("ListTrainingAudiencePeople");

        return endpoints;
    }
}
