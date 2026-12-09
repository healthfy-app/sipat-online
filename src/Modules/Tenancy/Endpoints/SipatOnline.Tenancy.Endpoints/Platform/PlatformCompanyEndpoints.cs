using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Tenancy.Endpoints.Platform;

/// <summary>The operation's companies: the list, a new one, and the plan, the people limit, the 3D character and the status of each.</summary>
public static class PlatformCompanyEndpoints
{
    public static IEndpointRouteBuilder MapPlatformCompanyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var companies = endpoints.MapGroup("/api/platform")
            .WithTags("Platform operations")
            .MapGroup("/companies")
            .WithTags("Company provisioning")
            .RequireAuthorization("ManagePlatform");

        companies.MapGet("/", async (
                IUseCase<ListCompaniesQuery, IReadOnlyList<TenantSummary>> listCompanies,
                CancellationToken cancellationToken) =>
            (await listCompanies.HandleAsync(new ListCompaniesQuery(), cancellationToken)).ToHttp(list => Results.Ok(list)))
            .WithName("ListCompanies");

        companies.MapPost("/", async (
                CreateTenantRequest request,
                IUseCase<CreateTenantRequest, TenantSummary> createCompany,
                CancellationToken cancellationToken) =>
            {
                var result = await createCompany.HandleAsync(request, cancellationToken);
                if (result.IsSuccess) return Results.Created($"/api/platform/companies/{result.Value.Id:D}", result.Value);
                // the plan and the limit were refused without their code, unlike the creation itself
                return result.Error.Code is "tenant.plan.invalid" or "tenant.people_limit.invalid"
                    ? WithoutCode(result.Error)
                    : ErrorResults.Problem(result.Error);
            })
            .WithName("ProvisionCompany");

        companies.MapPut("/{tenantId:guid}/plan", async (
                Guid tenantId,
                ChangeCompanyPlanRequest request,
                IUseCase<ChangeCompanyPlanCommand, CompanyPlan> changePlan,
                CancellationToken cancellationToken) =>
            {
                var result = await changePlan.HandleAsync(new ChangeCompanyPlanCommand(tenantId, request.Plan), cancellationToken);
                return result.IsSuccess ? Results.Ok(new { plan = result.Value.ToString() }) : WithoutCode(result.Error);
            })
            .WithName("ChangeCompanyPlan");

        // how many participants the company may have, as it was sold; null takes the limit away
        companies.MapPut("/{tenantId:guid}/people-limit", async (
                Guid tenantId,
                ChangePeopleLimitRequest request,
                IUseCase<ChangeCompanyPeopleLimitCommand, bool> changePeopleLimit,
                CancellationToken cancellationToken) =>
            {
                var result = await changePeopleLimit.HandleAsync(new ChangeCompanyPeopleLimitCommand(tenantId, request.MaxPeople), cancellationToken);
                return result.IsSuccess ? Results.Ok(new { request.MaxPeople }) : WithoutCode(result.Error);
            })
            .WithName("ChangePeopleLimit");

        // the 3D character of the company's people: on, as it starts, it is alive where the device draws it; off, it is its picture
        companies.MapPut("/{tenantId:guid}/avatar-3d", async (
                Guid tenantId,
                ChangeAvatar3dRequest request,
                IUseCase<ChangeCompanyAvatar3dCommand, bool> changeAvatar3d,
                CancellationToken cancellationToken) =>
            {
                var result = await changeAvatar3d.HandleAsync(new ChangeCompanyAvatar3dCommand(tenantId, request.Enabled), cancellationToken);
                return result.IsSuccess ? Results.Ok(new { avatar3d = result.Value }) : WithoutCode(result.Error);
            })
            .WithName("ChangeCompanyAvatar3d");

        // off: the company's address stops answering at once; on: it answers again (HTTPS returns with the next certificate run)
        companies.MapPut("/{tenantId:guid}/status", async (
                Guid tenantId,
                ChangeCompanyStatusRequest request,
                IUseCase<ChangeCompanyStatusCommand, bool> changeStatus,
                CancellationToken cancellationToken) =>
            {
                var result = await changeStatus.HandleAsync(new ChangeCompanyStatusCommand(tenantId, request.IsActive), cancellationToken);
                return result.IsSuccess ? Results.Ok(new { isActive = result.Value }) : WithoutCode(result.Error);
            })
            .WithName("ChangeCompanyStatus");

        return endpoints;
    }

    /// <summary>The refusal as these routes gave it so far: the status and the code as its title, without the code itself.</summary>
    private static IResult WithoutCode(DomainError error) =>
        Results.Problem(statusCode: ErrorResults.StatusOf(error.Kind), title: error.Code, detail: error.Message);
}
