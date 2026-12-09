using System.Security.Claims;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Api.Endpoints;

public static class PlatformEndpoints
{
    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform")
            .WithTags("Platform operations");

        var identity = platform.MapGroup("/identity")
            .WithTags("Platform identity");

        identity.MapPost("/login", async (
            LoginRequest request,
            HttpContext context,
            PlatformOperatorAuthenticationService authenticationService,
            LoginAttemptLimiter limiter,
            CancellationToken cancellationToken) =>
        {
            if (!await limiter.TryAcquireAsync(context, request.LoginIdentifier, cancellationToken))
            {
                return LoginAttemptLimiter.TooManyAttempts();
            }

            var signedIn = await authenticationService.SignInAsync(
                request.LoginIdentifier,
                request.Password,
                cancellationToken);
            return signedIn
                ? Results.NoContent()
                : Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Não foi possível autenticar.",
                    detail: "Login ou senha inválidos.");
        })
        .AllowAnonymous()
        .RequireRateLimiting("identity-auth")
        .WithName("SignInPlatformOperator");

        identity.MapGet("/session", async (
            HttpContext context,
            PlatformOperatorAuthenticationService authenticationService,
            IPlatformCourseVideoStorage videoStorage,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userId, out var id))
            {
                return Results.Unauthorized();
            }

            var session = await authenticationService.GetSessionAsync(id, cancellationToken);
            return session is null
                ? Results.Unauthorized()
                : Results.Ok(new IdentitySessionResponse(
                    session.Id, session.LoginIdentifier, session.DisplayName, CompanyLevel.Operation, [],
                    SessionCan.Of(CompanyReach.Operation, learns: false), VideoRelay.StorageOrigin(videoStorage), session.Roles));
        })
        .RequireAuthorization("ManagePlatform")
        .WithName("GetPlatformOperatorSession");

        identity.MapPost("/logout", async (
            HttpContext context,
            PlatformOperatorAuthenticationService authenticationService,
            CancellationToken cancellationToken) =>
        {
            await authenticationService.SignOutAsync(cancellationToken);
            return Results.NoContent();
        })
        .RequireAuthorization("ManagePlatform")
        .WithName("SignOutPlatformOperator");

        var companies = platform.MapGroup("/companies")
            .WithTags("Company provisioning")
            .RequireAuthorization("ManagePlatform");

        companies.MapGet("/", async (
            TenantProvisioningService tenantProvisioningService,
            CancellationToken cancellationToken) =>
        {
            var result = await tenantProvisioningService.ListAsync(cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .WithName("ListCompanies");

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

        companies.MapPost("/", async (
            CreateTenantRequest request,
            HttpContext context,
            TenantProvisioningService tenantProvisioningService,
            SipatOnline.Infrastructure.Tenancy.TenantPlanService planService,
            CancellationToken cancellationToken) =>
        {
            if (request.Plan is not null && !SipatOnline.Infrastructure.Tenancy.CompanyPlans.TryParse(request.Plan, out _))
            {
                return Results.Problem(statusCode: 400, title: "tenant.plan.invalid", detail: "Escolha um plano válido: Bronze, Prata, Ouro ou Diamante.");
            }

            if (request.MaxPeople is < 1 or > SipatOnline.Infrastructure.Tenancy.PeopleLimit.Maximum)
            {
                return Results.Problem(statusCode: 400, title: "tenant.people_limit.invalid", detail: "O limite de acessos deve ser um número a partir de 1, ou ficar em branco para não ter limite.");
            }

            var result = await tenantProvisioningService.CreateAsync(request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ToProblem(result.Error);
            }

            // a company created without a plan starts on the smallest one
            SipatOnline.Infrastructure.Tenancy.CompanyPlans.TryParse(request.Plan, out var plan);
            await planService.SetAsync(result.Value.Id, plan, cancellationToken);
            if (request.MaxPeople is { } maxPeople) await planService.SetMaxPeopleAsync(result.Value.Id, maxPeople, cancellationToken);
            return Results.Created($"/api/platform/companies/{result.Value.Id:D}", result.Value);
        })
        .WithName("ProvisionCompany");

        companies.MapPut("/{tenantId:guid}/plan", async (
            Guid tenantId,
            ChangeCompanyPlanRequest request,
            HttpContext context,
            SipatOnline.Infrastructure.Tenancy.TenantPlanService planService,
            CancellationToken cancellationToken) =>
        {
            if (!SipatOnline.Infrastructure.Tenancy.CompanyPlans.TryParse(request.Plan, out var plan))
            {
                return Results.Problem(statusCode: 400, title: "tenant.plan.invalid", detail: "Escolha um plano válido: Bronze, Prata, Ouro ou Diamante.");
            }

            var result = await planService.SetAsync(tenantId, plan, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(new { plan = result.Value.ToString() })
                : Results.Problem(statusCode: result.Error.Code == "tenant.plan.not_found" ? 404 : 403, title: result.Error.Code, detail: result.Error.Message);
        })
        .WithName("ChangeCompanyPlan");

        // how many participants the company may have, as it was sold; null takes the limit away
        companies.MapPut("/{tenantId:guid}/people-limit", async (
            Guid tenantId,
            ChangePeopleLimitRequest request,
            SipatOnline.Infrastructure.Tenancy.TenantPlanService planService,
            CancellationToken cancellationToken) =>
        {
            var result = await planService.SetMaxPeopleAsync(tenantId, request.MaxPeople, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(new { request.MaxPeople })
                : Results.Problem(
                    statusCode: result.Error.Code switch { "tenant.people_limit.not_found" => 404, "tenant.people_limit.invalid" => 400, _ => 403 },
                    title: result.Error.Code, detail: result.Error.Message);
        })
        .WithName("ChangePeopleLimit");

        // the 3D character of the company's people: on, as it starts, it is alive where the device draws it; off, it is its picture
        companies.MapPut("/{tenantId:guid}/avatar-3d", async (
            Guid tenantId,
            ChangeAvatar3dRequest request,
            SipatOnline.Infrastructure.Tenancy.TenantPlanService planService,
            CancellationToken cancellationToken) =>
        {
            var result = await planService.SetAvatar3dAsync(tenantId, request.Enabled, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(new { avatar3d = result.Value })
                : Results.Problem(statusCode: result.Error.Code == "tenant.avatar_3d.not_found" ? 404 : 403, title: result.Error.Code, detail: result.Error.Message);
        })
        .WithName("ChangeCompanyAvatar3d");

        // off: the company's address stops answering at once; on: it answers again (HTTPS returns with the next certificate run)
        companies.MapPut("/{tenantId:guid}/status", async (
            Guid tenantId,
            ChangeCompanyStatusRequest request,
            SipatOnline.Infrastructure.Tenancy.TenantPlanService planService,
            SipatOnline.Tenancy.Infrastructure.TenantHostCache hostCache,
            CancellationToken cancellationToken) =>
        {
            var result = await planService.SetActiveAsync(tenantId, request.IsActive, cancellationToken);
            if (!result.IsSuccess)
            {
                return Results.Problem(statusCode: result.Error.Code == "tenant.status.not_found" ? 404 : 403, title: result.Error.Code, detail: result.Error.Message);
            }

            hostCache.Forget(result.Value);
            return Results.Ok(new { isActive = request.IsActive });
        })
        .WithName("ChangeCompanyStatus");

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
            "tenant.provisioning.forbidden" or
                "identity.platform_directory.forbidden" or
                "identity.platform_user.forbidden" => StatusCodes.Status403Forbidden,
            "identity.platform_directory.pagination_invalid" => StatusCodes.Status400BadRequest,
            "identity.platform_directory.tenant_not_found" or
                "platform.user.tenant_not_found" => StatusCodes.Status404NotFound,
            "identity.platform_user.actor_required" => StatusCodes.Status400BadRequest,
            "platform.user.tenant_inactive" => StatusCodes.Status409Conflict,
            "tenant.key.duplicate" or "identity.login_identifier.duplicate" or "identity.admin.last" or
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

public sealed record ChangeCompanyPlanRequest(string? Plan);

public sealed record ChangePeopleLimitRequest(int? MaxPeople);

public sealed record ChangeAvatar3dRequest(bool Enabled);

public sealed record ChangeCompanyStatusRequest(bool IsActive);

public sealed record ChangeEmployeesStatusRequest(IReadOnlyList<Guid>? UserIds, bool IsActive);
