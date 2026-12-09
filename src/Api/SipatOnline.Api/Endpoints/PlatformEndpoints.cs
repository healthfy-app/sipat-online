using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Api.Endpoints;

public static class PlatformEndpoints
{
    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform")
            .WithTags("Platform operations");

        var companies = platform.MapGroup("/companies")
            .WithTags("Company provisioning")
            .RequireAuthorization("ManagePlatform");

        companies.MapGet("/{tenantId:guid}/employees", async (
            Guid tenantId,
            Guid? unitId,
            bool? unplaced,
            string? search,
            bool? includeInactive,
            int? offset,
            int? limit,
            PlatformUserDirectoryService userDirectoryService,
            CancellationToken cancellationToken) =>
        {
            var result = await userDirectoryService.ListCompanyEmployeesAsync(
                tenantId,
                PeopleScope.Asked(unitId, unplaced),
                search,
                includeInactive ?? false,
                offset ?? 0,
                limit ?? 50,
                cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .WithName("ListPlatformCompanyEmployees");

        companies.MapPut("/{tenantId:guid}/employees/status", async (
            Guid tenantId,
            ChangeEmployeesStatusRequest request,
            HttpContext context,
            PlatformUserDirectoryService userDirectoryService,
            CancellationToken cancellationToken) =>
        {
            var result = await userDirectoryService.ChangeCompanyEmployeesStatusAsync(
                tenantId,
                request.UserIds,
                request.IsActive,
                cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .WithName("ChangePlatformCompanyEmployeesStatus");

        platform.MapGet("/dashboard", async (
            PlatformUserDirectoryService userDirectoryService,
            CancellationToken cancellationToken) =>
        {
            var result = await userDirectoryService.ListCompaniesAsync(cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization("ManagePlatform")
        .WithName("GetPlatformDashboard");

        platform.MapGet("/users", async (
            int? offset,
            int? limit,
            Guid? tenantId,
            string? search,
            string? role,
            PlatformUserDirectoryService userDirectoryService,
            CancellationToken cancellationToken) =>
        {
            var result = await userDirectoryService.ListAsync(
                tenantId,
                search,
                role,
                offset ?? 0,
                limit ?? 50,
                cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization("ManagePlatform")
        .WithName("ListPlatformUsers");

        platform.MapPost("/users", async (
            CreatePlatformUserRequest request,
            HttpContext context,
            PlatformUserManagementService userManagementService,
            CancellationToken cancellationToken) =>
        {
            var result = await userManagementService.ProvisionAsync(
                request.TenantId,
                new ProvisionUserRequest(
                    request.LoginIdentifier,
                    request.DisplayName,
                    request.InitialPassword,
                    request.Role),
                cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/platform/users/{result.Value.Id:D}", result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization("ManagePlatform")
        .WithName("ProvisionPlatformUser");

        return endpoints;
    }

    private static IResult ToProblem(DomainError error)
    {
        var statusCode = error.Code switch
        {
            "identity.platform_directory.forbidden" or
                "identity.platform_user.forbidden" => StatusCodes.Status403Forbidden,
            "identity.platform_directory.pagination_invalid" => StatusCodes.Status400BadRequest,
            "identity.platform_directory.tenant_not_found" or
                "platform.user.tenant_not_found" => StatusCodes.Status404NotFound,
            "identity.platform_user.actor_required" => StatusCodes.Status400BadRequest,
            "platform.user.tenant_inactive" => StatusCodes.Status409Conflict,
            "identity.login_identifier.duplicate" or "identity.admin.last" or
                SipatOnline.Infrastructure.Tenancy.PeopleLimit.ErrorCode => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return Results.Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }

}

public sealed record CreatePlatformUserRequest(
    Guid TenantId,
    string LoginIdentifier,
    string DisplayName,
    string InitialPassword,
    string Role);

public sealed record ChangeEmployeesStatusRequest(IReadOnlyList<Guid>? UserIds, bool IsActive);
