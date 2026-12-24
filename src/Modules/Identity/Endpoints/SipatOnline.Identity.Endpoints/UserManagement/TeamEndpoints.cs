using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Identity.Endpoints.UserManagement;

/// <summary>Who takes care of the company and of each unit of it: the team, and the units given to one person or to many.</summary>
public static class TeamEndpoints
{
    public static IEndpointRouteBuilder MapTeamEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/users")
            .WithTags("User management")
            .RequireAuthorization("ManageUnits");

        // who takes care of the company and of each unit of it, and what was given and taken
        endpoints.MapGet("/api/admin/team", async (
                IUseCase<GetCompanyTeamQuery, CompanyTeamView> getTeam,
                HttpContext context,
                CancellationToken cancellationToken) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return (await getTeam.HandleAsync(new GetCompanyTeamQuery(), cancellationToken)).ToHttp(team => TypedResults.Ok(CompanyTeamResponse.Of(team)));
            })
            .WithTags("User management")
            .RequireAuthorization("ManageCompany")
            .WithName("GetCompanyTeam");

        // the units one person coordinates, in place of the ones they had; none takes the coordination from them
        group.MapPut("/{userId:guid}/coordination", async (
                Guid userId,
                SetCoordinationRequest request,
                IUseCase<SetCoordinationCommand, Coordination> setCoordination,
                CancellationToken cancellationToken) =>
            (await setCoordination.HandleAsync(new SetCoordinationCommand(userId, request.UnitIds), cancellationToken))
                .ToHttp(coordination => TypedResults.Ok(coordination)))
            .RequireAuthorization("ManageCompany")
            .WithName("SetCoordination");

        // many at once, on top of what each one already coordinates
        group.MapPost("/coordination", async (
                DelegationRequest request,
                IUseCase<DelegationRequest, Delegation> delegateCoordination,
                CancellationToken cancellationToken) =>
            (await delegateCoordination.HandleAsync(request, cancellationToken)).ToHttp(delegation => TypedResults.Ok(delegation)))
            .RequireAuthorization("ManageCompany")
            .WithName("DelegateCoordination");

        return endpoints;
    }
}
