using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Sessions;

namespace SipatOnline.Identity.Endpoints.Sessions;

/// <summary>Entering and leaving the operation of SIPAT Online, and who is inside.</summary>
public static class OperatorSessionEndpoints
{
    public static IEndpointRouteBuilder MapOperatorSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var identity = endpoints.MapGroup("/api/platform/identity")
            .WithTags("Platform operations", "Platform identity");

        identity.MapPost("/login", async (
                LoginRequest request,
                HttpContext context,
                IUseCase<SignInOperatorCommand, Done> signIn,
                CancellationToken cancellationToken) =>
            {
                var result = await signIn.HandleAsync(
                    new SignInOperatorCommand(context.Request.Host.Host, request.LoginIdentifier, request.Password),
                    cancellationToken);
                return result.ToHttp(_ => Results.NoContent());
            })
            .AllowAnonymous()
            .RequireRateLimiting(SessionEndpoints.SignInPolicy)
            .WithName("SignInPlatformOperator");

        identity.MapGet("/session", async (
                IUseCase<GetOperatorSessionQuery, IdentitySession> getSession,
                HttpContext context,
                CancellationToken cancellationToken) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                var session = await getSession.HandleAsync(new GetOperatorSessionQuery(), cancellationToken);
                return session.IsSuccess ? Results.Ok(IdentitySessionResponse.Of(session.Value)) : Results.Unauthorized();
            })
            .RequireAuthorization("ManagePlatform")
            .WithName("GetPlatformOperatorSession");

        identity.MapPost("/logout", async (IUseCase<SignOutCommand, Done> signOut, CancellationToken cancellationToken) =>
            {
                await signOut.HandleAsync(new SignOutCommand(), cancellationToken);
                return Results.NoContent();
            })
            .RequireAuthorization("ManagePlatform")
            .WithName("SignOutPlatformOperator");

        return endpoints;
    }
}
