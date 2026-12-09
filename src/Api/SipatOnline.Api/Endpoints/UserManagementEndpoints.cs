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

public sealed record SetCoordinationRequest(IReadOnlyList<Guid>? UnitIds);
