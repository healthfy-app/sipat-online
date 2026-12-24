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

        MapCompanies(companies);
        MapWhatWasSold(companies);
        MapFeatures(companies);
        MapStanding(companies);
        MapAccess(companies);
        return endpoints;
    }

    /// <summary>Every company, and a new one.</summary>
    private static void MapCompanies(RouteGroupBuilder companies)
    {
        companies.MapGet("/", async (
                IUseCase<ListCompaniesQuery, IReadOnlyList<TenantSummary>> listCompanies,
                CancellationToken cancellationToken) =>
            (await listCompanies.HandleAsync(new ListCompaniesQuery(), cancellationToken)).ToHttp(list => TypedResults.Ok(list)))
            .WithName("ListCompanies");

        companies.MapPost("/", async (
                CreateTenantRequest request,
                IUseCase<CreateTenantRequest, TenantSummary> createCompany,
                CancellationToken cancellationToken) =>
            (await createCompany.HandleAsync(request, cancellationToken))
                .ToHttp(company => TypedResults.Created($"/api/platform/companies/{company.Id:D}", company)))
            .WithName("ProvisionCompany");
    }

    /// <summary>The plan and how many people it takes, as it was sold.</summary>
    private static void MapWhatWasSold(RouteGroupBuilder companies)
    {
        companies.MapPut("/{tenantId:guid}/plan", async (
                Guid tenantId,
                ChangeCompanyPlanRequest request,
                IUseCase<ChangeCompanyPlanCommand, CompanyPlan> changePlan,
                CancellationToken cancellationToken) =>
            (await changePlan.HandleAsync(new ChangeCompanyPlanCommand(tenantId, request.Plan), cancellationToken))
                .ToHttp(plan => TypedResults.Ok(new CompanyPlanAnswer(plan.ToString()))))
            .WithName("ChangeCompanyPlan");

        // how many participants the company may have, as it was sold; null takes the limit away
        companies.MapPut("/{tenantId:guid}/people-limit", async (
                Guid tenantId,
                ChangePeopleLimitRequest request,
                IUseCase<ChangeCompanyPeopleLimitCommand, Done> changePeopleLimit,
                CancellationToken cancellationToken) =>
            (await changePeopleLimit.HandleAsync(new ChangeCompanyPeopleLimitCommand(tenantId, request.MaxPeople), cancellationToken))
                .ToHttp(_ => TypedResults.Ok(new PeopleLimitAnswer(request.MaxPeople))))
            .WithName("ChangePeopleLimit");
    }

    /// <summary>What the operation turns on and off in the company.</summary>
    private static void MapFeatures(RouteGroupBuilder companies)
    {
        // the 3D character of the company's people: on, as it starts, it is alive where the device draws it; off, it is its picture
        companies.MapPut("/{tenantId:guid}/avatar-3d", async (
                Guid tenantId,
                ChangeAvatar3dRequest request,
                IUseCase<ChangeCompanyAvatar3dCommand, Done> changeAvatar3d,
                CancellationToken cancellationToken) =>
            (await changeAvatar3d.HandleAsync(new ChangeCompanyAvatar3dCommand(tenantId, request.Enabled), cancellationToken))
                .ToHttp(_ => TypedResults.Ok(new Avatar3dAnswer(request.Enabled))))
            .WithName("ChangeCompanyAvatar3d");

        // the prize draw at the end of each training: off, as every company starts, nobody of it sees one
        companies.MapPut("/{tenantId:guid}/draw", async (
                Guid tenantId,
                ChangeDrawRequest request,
                IUseCase<ChangeCompanyDrawCommand, Done> changeDraw,
                CancellationToken cancellationToken) =>
            (await changeDraw.HandleAsync(new ChangeCompanyDrawCommand(tenantId, request.Enabled), cancellationToken))
                .ToHttp(_ => TypedResults.Ok(new DrawAnswer(request.Enabled))))
            .WithName("ChangeCompanyDraw");

        // every switch of the company in one answer, for the operation's "Funcionalidades" page
        companies.MapGet("/{tenantId:guid}/features", async (
                Guid tenantId,
                IUseCase<CompanyFeaturesQuery, CompanyFeatures> getFeatures,
                CancellationToken cancellationToken) =>
            (await getFeatures.HandleAsync(new CompanyFeaturesQuery(tenantId), cancellationToken)).ToHttp(features => TypedResults.Ok(features)))
            .WithName("GetCompanyFeatures");
    }

    /// <summary>A client or a demonstration, where it is, and whether its address answers.</summary>
    private static void MapStanding(RouteGroupBuilder companies)
    {
        // a demonstration company works as any other; the operation only stops counting it as a client
        companies.MapPut("/{tenantId:guid}/demo", async (
                Guid tenantId,
                ChangeDemoRequest request,
                IUseCase<ChangeCompanyDemoCommand, Done> changeDemo,
                CancellationToken cancellationToken) =>
            (await changeDemo.HandleAsync(new ChangeCompanyDemoCommand(tenantId, request.IsDemo), cancellationToken))
                .ToHttp(_ => TypedResults.Ok(new DemoAnswer(request.IsDemo))))
            .WithName("ChangeCompanyDemo");

        // where the company is, for the operation's map; null takes it off the map
        companies.MapPut("/{tenantId:guid}/city", async (
                Guid tenantId,
                ChangeCityRequest request,
                IUseCase<ChangeCompanyCityCommand, CompanyCity> changeCity,
                CancellationToken cancellationToken) =>
            (await changeCity.HandleAsync(new ChangeCompanyCityCommand(tenantId, request.CityCode, request.Contact, request.Address), cancellationToken))
                .ToHttp(city => TypedResults.Ok(city)))
            .WithName("ChangeCompanyCity");

        // off: the company's address stops answering at once; on: it answers again (HTTPS returns with the next certificate run)
        companies.MapPut("/{tenantId:guid}/status", async (
                Guid tenantId,
                ChangeCompanyStatusRequest request,
                IUseCase<ChangeCompanyStatusCommand, Done> changeStatus,
                CancellationToken cancellationToken) =>
            (await changeStatus.HandleAsync(new ChangeCompanyStatusCommand(tenantId, request.IsActive), cancellationToken))
                .ToHttp(_ => TypedResults.Ok(new CompanyStatusAnswer(request.IsActive))))
            .WithName("ChangeCompanyStatus");
    }

    /// <summary>Until when the company is open, and each time that was changed.</summary>
    private static void MapAccess(RouteGroupBuilder companies)
    {
        // the last day the company is open; null is no term
        companies.MapPut("/{tenantId:guid}/access", async (
                Guid tenantId,
                ChangeCompanyAccessRequest request,
                IUseCase<ChangeCompanyAccessCommand, CompanySettings> changeAccess,
                CancellationToken cancellationToken) =>
            (await changeAccess.HandleAsync(new ChangeCompanyAccessCommand(tenantId, request.AccessUntil, request.Reason), cancellationToken))
                .ToHttp(company => TypedResults.Ok(new CompanyAccessAnswer(company.AccessUntil))))
            .WithName("ChangeCompanyAccess");

        // each time the company was opened again, by the site or by the operation, and the latest changes of its last day
        companies.MapGet("/{tenantId:guid}/renewals", async (
                Guid tenantId,
                IUseCase<ListCompanyRenewalsQuery, CompanyRenewals> listRenewals,
                CancellationToken cancellationToken) =>
            (await listRenewals.HandleAsync(new ListCompanyRenewalsQuery(tenantId), cancellationToken))
                .ToHttp(renewals => TypedResults.Ok(renewals)))
            .WithName("ListCompanyRenewals");
    }
}
