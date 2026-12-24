using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.PlanSubjects;

namespace SipatOnline.Learning.Endpoints.PlanSubjects;

/// <summary>Which assuntos each plan can use, for the operator: everything is available unless taken out.</summary>
public static class PlanSubjectEndpoints
{
    public static IEndpointRouteBuilder MapPlanSubjectEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var subjects = endpoints.MapGroup("/api/platform/catalog/plan-subjects")
            .WithTags("Plan subjects")
            .RequireAuthorization("ManagePlatform");

        subjects.MapGet("/", async (IUseCase<GetPlanSubjectsQuery, PlanOffers> get, CancellationToken cancellationToken) =>
            (await get.HandleAsync(new GetPlanSubjectsQuery(), cancellationToken)).ToHttp(offers => TypedResults.Ok(PlanSubjectsResponse.From(offers))))
            .WithName("GetPlanSubjects");

        subjects.MapPut("/{plan}", async (
            string plan, SetPlanSubjectsRequest request, IUseCase<SetPlanSubjectsCommand, Done> set, CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetPlanSubjectsCommand(plan, request.ExcludedCourseIds), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("SetPlanSubjects");

        // an assunto with a company's internal videos: only that company sees it, and only on Diamante
        subjects.MapPut("/courses/{courseId:guid}/company", async (
            Guid courseId, SetSubjectCompanyRequest request, IUseCase<SetSubjectCompanyCommand, Done> set, CancellationToken cancellationToken) =>
            (await set.HandleAsync(new SetSubjectCompanyCommand(courseId, request.CompanyId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .WithName("SetSubjectCompany");

        return endpoints;
    }
}
