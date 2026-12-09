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
