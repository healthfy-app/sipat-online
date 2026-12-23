using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Learning.Endpoints.Distribution;

/// <summary>The operation hands a company's training a course of the catalog, or a whole program.</summary>
public static class DistributionEndpoints
{
    public static IEndpointRouteBuilder MapDistributionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var company = endpoints.MapGroup("/api/platform/companies/{companyId:guid}/learning").RequireAuthorization("ManagePlatform");

        company.MapGet("", async (
                Guid companyId, IUseCase<CompanyLearningQuery, CompanyLearningCatalog> getLearning, CancellationToken cancellationToken) =>
            (await getLearning.HandleAsync(new CompanyLearningQuery(companyId), cancellationToken)).ToHttp(catalog => Results.Ok(catalog)));

        company.MapPost("/sipats/{sipatId:guid}/courses/{courseId:guid}", async (
                Guid companyId,
                Guid sipatId,
                Guid courseId,
                IUseCase<DistributeCourseCommand, Guid> distribute,
                CancellationToken cancellationToken) =>
            (await distribute.HandleAsync(new DistributeCourseCommand(companyId, sipatId, courseId), cancellationToken))
                .ToHttp(trackId => Results.Ok(new DistributedCourseResponse(trackId))));

        company.MapPost("/sipats/{sipatId:guid}/programs/{programId:guid}", async (
                Guid companyId,
                Guid sipatId,
                Guid programId,
                IUseCase<ApplyProgramCommand, ProgramApplication> apply,
                CancellationToken cancellationToken) =>
            (await apply.HandleAsync(new ApplyProgramCommand(companyId, sipatId, programId), cancellationToken))
                .ToHttp(application => Results.Ok(ProgramApplicationResponse.From(application))));

        return endpoints;
    }
}
