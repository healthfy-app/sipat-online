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

    private static IResult ToProblem(DomainError error) => RouteErrorStatuses.Platform.Problem(error);

}

public sealed record CreatePlatformUserRequest(
    Guid TenantId,
    string LoginIdentifier,
    string DisplayName,
    string InitialPassword,
    string Role);

