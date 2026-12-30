using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Endpoints.Platform;

/// <summary>The operation's lists of every company and of the people in them.</summary>
public static class PlatformDirectoryEndpoints
{
    public static IEndpointRouteBuilder MapPlatformDirectoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform").WithTags("Platform operations");
        var companies = platform.MapGroup("/companies").WithTags("Company provisioning").RequireAuthorization("ManagePlatform");
        companies.MapGet("/{tenantId:guid}", async (Guid tenantId, IUseCase<GetPlatformCompanyQuery, PlatformCompanyOverview> get, CancellationToken cancellationToken) =>
                (await get.HandleAsync(new GetPlatformCompanyQuery(tenantId), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .WithName("GetPlatformCompany");
        companies.MapGet("/{tenantId:guid}/employees", async (Guid tenantId, Guid? unitId, bool? unplaced, string? search, bool? includeInactive, int? offset, int? limit, string? sort, bool? descending,
                IUseCase<ListPlatformEmployeesQuery, PlatformCompanyEmployeePage> list, CancellationToken cancellationToken) =>
                (await list.HandleAsync(new ListPlatformEmployeesQuery(tenantId, PeopleScope.Asked(unitId, unplaced), search, includeInactive ?? false, offset ?? 0, limit ?? 50, sort, descending),
                    cancellationToken)).ToHttp(page => TypedResults.Ok(CompanyEmployeesResponse.Of(page))))
            .WithName("ListPlatformCompanyEmployees");
        companies.MapPut("/{tenantId:guid}/employees/status", async (Guid tenantId, ChangeEmployeesStatusRequest request,
                IUseCase<ChangePlatformEmployeesCommand, PlatformEmployeeStatusChange> change, CancellationToken cancellationToken) =>
                (await change.HandleAsync(new ChangePlatformEmployeesCommand(tenantId, request.UserIds, request.IsActive), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .WithName("ChangePlatformCompanyEmployeesStatus");
        // the signup of the company's login page; off, only who has the key of a link signs up
        companies.MapPut("/{tenantId:guid}/login-signup", async (Guid tenantId, ChangeCompanySignupRequest request,
                IUseCase<ChangeCompanySignupCommand, Done> change, CancellationToken cancellationToken) =>
                (await change.HandleAsync(new ChangeCompanySignupCommand(tenantId, request.Enabled), cancellationToken)).ToHttp(_ => TypedResults.Ok(new CompanySignupResponse(request.Enabled))))
            .WithName("ChangeCompanyLoginSignup");
        // where the units are, for the operation's map; null takes one off it
        platform.MapGet("/units", async (IUseCase<ListUnitPlacesQuery, IReadOnlyList<UnitPlace>> list, CancellationToken cancellationToken) =>
                (await list.HandleAsync(new ListUnitPlacesQuery(), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManagePlatform").WithName("ListUnitPlaces");
        companies.MapPut("/{tenantId:guid}/units/{unitId:guid}/city", async (Guid tenantId, Guid unitId, ChangeUnitCityRequest request,
                IUseCase<ChangeUnitCityCommand, UnitCity> change, CancellationToken cancellationToken) =>
                (await change.HandleAsync(new ChangeUnitCityCommand(tenantId, unitId, request.CityCode, request.Contact, request.Address), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .WithName("ChangeUnitCity");
        platform.MapGet("/dashboard", async (IUseCase<ListPlatformCompaniesQuery, IReadOnlyList<PlatformCompanyOverview>> list, CancellationToken cancellationToken) =>
                (await list.HandleAsync(new ListPlatformCompaniesQuery(), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManagePlatform").WithName("GetPlatformDashboard");
        platform.MapGet("/users", async (int? offset, int? limit, Guid? tenantId, string? search, string? role,
                IUseCase<ListPlatformUsersQuery, Page<PlatformUserSummary>> list, CancellationToken cancellationToken) =>
                (await list.HandleAsync(new ListPlatformUsersQuery(tenantId, search, role, offset ?? 0, limit ?? 50), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .RequireAuthorization("ManagePlatform").WithName("ListPlatformUsers");
        platform.MapPost("/users", async (CreatePlatformUserRequest request,
                IUseCase<ProvisionPlatformUserCommand, PlatformUserSummary> provision, CancellationToken cancellationToken) =>
                (await provision.HandleAsync(new ProvisionPlatformUserCommand(request.TenantId,
                    new ProvisionUserRequest(request.LoginIdentifier, request.DisplayName, request.InitialPassword, request.Role)), cancellationToken))
                .ToHttp(user => TypedResults.Created($"/api/platform/users/{user.Id:D}", user)))
            .RequireAuthorization("ManagePlatform").WithName("ProvisionPlatformUser");
        return endpoints;
    }
}
