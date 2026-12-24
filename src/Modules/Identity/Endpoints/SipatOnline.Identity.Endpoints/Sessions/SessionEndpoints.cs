using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Sessions;

namespace SipatOnline.Identity.Endpoints.Sessions;

/// <summary>Entering and leaving the company, and who is inside: the session is what the pages ask first.</summary>
public static class SessionEndpoints
{
    /// <summary>The per-address limit of the logins, only a flood guard; the guard against guessing is per login.</summary>
    public const string SignInPolicy = "identity-auth";

    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/identity")
            .WithTags("Identity");

        group.MapGet("/antiforgery", (IAntiforgery antiforgery, HttpContext context) =>
                TypedResults.Ok(new AntiforgeryTokenResponse(antiforgery.GetAndStoreTokens(context).RequestToken)))
            .AllowAnonymous()
            .WhenCompanyCloses(StillAnswers.Everyone)
            .WithDescription("The token every write of this session carries.")
            .WithName("GetAntiforgeryToken");

        group.MapGet("/session", async (
                IUseCase<GetSessionQuery, IdentitySession> getSession,
                HttpContext context,
                CancellationToken cancellationToken) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return (await getSession.HandleAsync(new GetSessionQuery(), cancellationToken))
                    .ToHttp(session => TypedResults.Ok(IdentitySessionResponse.Of(session)));
            })
            .RequireAuthorization()
            .WhenCompanyCloses(StillAnswers.Everyone)
            .WithName("GetIdentitySession");

        group.MapPost("/login", async (
                LoginRequest request,
                HttpContext context,
                IUseCase<SignInCommand, Done> signIn,
                CancellationToken cancellationToken) =>
            {
                var result = await signIn.HandleAsync(
                    new SignInCommand(context.Request.Host.Host, request.LoginIdentifier, request.Password),
                    cancellationToken);
                return result.ToHttp(_ => TypedResults.NoContent());
            })
            .AllowAnonymous()
            .RequireRateLimiting(SignInPolicy)
            .WithName("SignIn");

        group.MapPost("/logout", async (IUseCase<SignOutCommand, Done> signOut, CancellationToken cancellationToken) =>
            {
                await signOut.HandleAsync(new SignOutCommand(), cancellationToken);
                return TypedResults.NoContent();
            })
            .RequireAuthorization()
            .WhenCompanyCloses(StillAnswers.Everyone)
            .WithName("SignOut");

        return endpoints;
    }
}
