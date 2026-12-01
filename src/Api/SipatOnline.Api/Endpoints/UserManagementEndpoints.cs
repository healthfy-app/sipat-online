using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Api.Endpoints;

public static class UserManagementEndpoints
{
    public static IEndpointRouteBuilder MapUserManagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/users")
            .WithTags("User management")
            .RequireAuthorization("ManageUnits");

        group.MapGet("/", async (
            int? offset,
            int? limit,
            UserApplicationService userService,
            CancellationToken cancellationToken) =>
        {
            var result = await userService.ListAsync(
                new ListUsersRequest(offset ?? 0, limit ?? 50),
                cancellationToken);
            if (!result.IsSuccess)
            {
                return ToProblem(result.Error);
            }

            var page = result.Value;
            return Results.Ok(new UserListResponse(
                page.Offset,
                page.Limit,
                page.TotalCount,
                page.Items.Select(ToResponse).ToArray()));
        })
        .RequireAuthorization("ManageCompany")
        .WithName("ListUsers");

        endpoints.MapGet("/api/admin/users/participants", async (
            int? offset,
            int? limit,
            Guid? unitId,
            bool? unplaced,
            UserApplicationService userService,
            ICompanyReach companyReach,
            ICurrentActor actor,
            CancellationToken cancellationToken) =>
        {
            var result = await userService.ListParticipantsAsync(
                new ListUsersRequest(offset ?? 0, limit ?? 50, unitId, unplaced ?? false),
                cancellationToken);
            if (!result.IsSuccess)
            {
                return ToProblem(result.Error);
            }

            var page = result.Value;
            // what each one is, and what whoever asks may do about them: the page shows no button that would be refused
            var reach = await companyReach.CurrentAsync(cancellationToken);
            var me = Guid.TryParse(actor.UserId, out var id) ? id : (Guid?)null;
            return Results.Ok(new UserListResponse(
                page.Offset,
                page.Limit,
                page.TotalCount,
                page.Items.Select(user =>
                {
                    var standing = page.Standings?.GetValueOrDefault(user.Id.Value);
                    return ToResponse(user) with
                    {
                        Level = standing?.Level,
                        Power = standing is null ? null : reach.Over(standing.Level, standing.UnitId, user.Id.Value == me)
                    };
                }).ToArray()));
        })
        .RequireAuthorization("ManageUnits")
        .WithName("ListParticipants");

        endpoints.MapGet("/api/admin/users/participants/profiles", async (
            Guid? unitId,
            bool? unplaced,
            SipatOnline.Infrastructure.Identity.ParticipantProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var result = await profiles.ListAsync(SipatOnline.BuildingBlocks.Application.PeopleScope.Asked(unitId, unplaced), cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .RequireAuthorization("ManageUnits")
        .WithName("ListParticipantProfiles");

        group.MapPut("/{userId:guid}/profile", async (
            Guid userId,
            SipatOnline.Infrastructure.Identity.ChangeProfileRequest request,
            SipatOnline.Infrastructure.Identity.ParticipantProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var result = await profiles.ChangeAsync(userId, request, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .WithName("ChangeParticipantProfile");

        group.MapPut("/placement", async (
            SipatOnline.Infrastructure.Identity.ChangePlacementRequest request,
            SipatOnline.Infrastructure.Identity.ParticipantProfileService profiles,
            CancellationToken cancellationToken) =>
        {
            var result = await profiles.ChangePlacementAsync(request, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .WithName("ChangeParticipantsPlacement");

        group.MapPost("/", async (
            ProvisionUserRequest request,
            HttpContext context,
            UserApplicationService userService,
            SipatOnline.Infrastructure.Learning.LearningDistributionService distribution,
            SipatOnline.BuildingBlocks.Application.ITenantContext tenantContext,
            CancellationToken cancellationToken) =>
        {
            var result = await userService.ProvisionAsync(request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ToProblem(result.Error);
            }

            var user = result.Value;
            // someone who arrives while a SIPAT is live starts with its days already there
            if (tenantContext.CurrentTenantId is { IsEmpty: false } tenant)
            {
                await distribution.EnsureAssignmentsAsync(tenant.Value, user.Id.Value, cancellationToken);
            }

            var response = ToResponse(user);
            return Results.Created($"/api/admin/users/{user.Id.Value:D}", response);
        })
        .RequireAuthorization("ManageCompany")
        .WithName("ProvisionUser");

        group.MapPut("/{userId:guid}/display-name", async (
            Guid userId,
            ChangeDisplayNameRequest request,
            HttpContext context,
            UserApplicationService userService,
            CancellationToken cancellationToken) =>
        {
            var result = await userService.RenameAsync(
                new UserId(userId),
                request.DisplayName,
                cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ToResponse(result.Value))
                : ToProblem(result.Error);
        })
        .WithName("RenameUser");

        group.MapPut("/{userId:guid}/status", async (
            Guid userId,
            ChangeUserStatusRequest request,
            HttpContext context,
            UserApplicationService userService,
            CancellationToken cancellationToken) =>
        {
            var result = await userService.ChangeActiveStatusAsync(
                new UserId(userId),
                request.IsActive,
                cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ToResponse(result.Value))
                : ToProblem(result.Error);
        })
        .WithName("ChangeUserStatus");

        group.MapPut("/{userId:guid}/login", async (
            Guid userId,
            ChangeLoginRequest request,
            HttpContext context,
            SipatOnline.Infrastructure.Identity.EmployeeCredentialService credentials,
            CancellationToken cancellationToken) =>
        {
            var result = await credentials.ChangeLoginAsync(userId, request.LoginIdentifier, cancellationToken);
            return result.IsSuccess ? Results.Ok(new { loginIdentifier = result.Value }) : ToProblem(result.Error);
        })
        .WithName("ChangeEmployeeLogin");

        group.MapPut("/{userId:guid}/password", async (
            Guid userId,
            ResetPasswordRequest request,
            HttpContext context,
            SipatOnline.Infrastructure.Identity.EmployeeCredentialService credentials,
            CancellationToken cancellationToken) =>
        {
            var result = await credentials.ResetPasswordAsync(userId, request.NewPassword, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);
        })
        .WithName("ResetEmployeePassword");

        // a collaborator starts (or stops) administrating the company, with the same account
        group.MapPut("/{userId:guid}/administrator", async (
            Guid userId,
            SipatOnline.Infrastructure.Identity.CompanyAccountService accounts,
            CancellationToken cancellationToken) =>
        {
            var result = await accounts.PromoteAsync(userId, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);
        })
        .RequireAuthorization("ManageCompany")
        .WithName("PromoteToAdministrator");

        group.MapDelete("/{userId:guid}/administrator", async (
            Guid userId,
            SipatOnline.Infrastructure.Identity.CompanyAccountService accounts,
            CancellationToken cancellationToken) =>
        {
            var result = await accounts.DemoteAsync(userId, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);
        })
        .RequireAuthorization("ManageCompany")
        .WithName("RemoveAdministrator");

        // who takes care of the company and of each unit of it, and what was given and taken
        endpoints.MapGet("/api/admin/team", async (
            SipatOnline.Infrastructure.Identity.UnitCoordination coordination,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var result = await coordination.TeamAsync(cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .WithTags("User management")
        .RequireAuthorization("ManageCompany")
        .WithName("GetCompanyTeam");

        // the units one person coordinates, in place of the ones they had; none takes the coordination from them
        group.MapPut("/{userId:guid}/coordination", async (
            Guid userId,
            SetCoordinationRequest request,
            SipatOnline.Infrastructure.Identity.UnitCoordination coordination,
            CancellationToken cancellationToken) =>
        {
            var result = await coordination.SetAsync(userId, request.UnitIds, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .RequireAuthorization("ManageCompany")
        .WithName("SetCoordination");

        // many at once, on top of what each one already coordinates
        group.MapPost("/coordination", async (
            SipatOnline.Infrastructure.Identity.DelegationRequest request,
            SipatOnline.Infrastructure.Identity.UnitCoordination coordination,
            CancellationToken cancellationToken) =>
        {
            var result = await coordination.DelegateAsync(request, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .RequireAuthorization("ManageCompany")
        .WithName("DelegateCoordination");

        // takes the access away, erasing nothing; who cannot be taken out comes back with the reason
        group.MapPost("/delete", async (
            DeleteUsersRequest request,
            SipatOnline.Infrastructure.Identity.CompanyAccountService accounts,
            CancellationToken cancellationToken) =>
        {
            var result = await accounts.DeleteAsync(request.UserIds, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .WithName("DeleteUsers");

        group.MapPost("/import", async (
            SipatOnline.Infrastructure.Identity.ImportRequest request,
            SipatOnline.Infrastructure.Identity.ParticipantImportService import,
            CancellationToken cancellationToken) =>
        {
            var result = await import.ImportAsync(request, cancellationToken);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        })
        .WithName("ImportParticipants");

        return endpoints;
    }

    private static UserResponse ToResponse(User user) =>
        new(
            user.Id.Value,
            user.LoginIdentifier.Value,
            user.DisplayName.Value,
            user.IsActive);

    private static IResult ToProblem(DomainError error)
    {
        var statusCode = error.Code switch
        {
            "identity.forbidden" or "identity.role.assignment_forbidden" => StatusCodes.Status403Forbidden,
            "user.not_found" => StatusCodes.Status404NotFound,
            "identity.login_identifier.duplicate" or "profile.registration.duplicate" or
                "identity.admin.last" or "identity.admin.already" or "identity.coordination.refused" or "identity.self" or "user.inactive" or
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

public sealed record ChangeDisplayNameRequest(string? DisplayName);

public sealed record SetCoordinationRequest(IReadOnlyList<Guid>? UnitIds);

public sealed record UserListResponse(
    int Offset,
    int Limit,
    int TotalCount,
    IReadOnlyList<UserResponse> Items);

public sealed record ChangeLoginRequest(string? LoginIdentifier);

public sealed record ResetPasswordRequest(string? NewPassword);

public sealed record DeleteUsersRequest(IReadOnlyList<Guid>? UserIds);
