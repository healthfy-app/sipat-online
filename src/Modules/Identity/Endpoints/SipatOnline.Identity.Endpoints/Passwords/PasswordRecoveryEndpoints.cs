using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Endpoints.Sessions;

namespace SipatOnline.Identity.Endpoints.Passwords;

/// <summary>
/// "Esqueci minha senha", at the login page of a company: asking for the way back in, and choosing the new password with
/// the key of the link. Both are for who is not signed in, under the same flood guard as the login.
/// </summary>
public static class PasswordRecoveryEndpoints
{
    public static IEndpointRouteBuilder MapPasswordRecoveryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/identity/password")
            .WithTags("Identity");

        // answers the same whether the login exists or not
        group.MapPost("/forgot", async (
                ForgotPasswordRequest request,
                HttpContext context,
                IUseCase<ForgotPasswordCommand, Done> forgot,
                CancellationToken cancellationToken) =>
            (await forgot.HandleAsync(new ForgotPasswordCommand(context.Request.Host.Host, request.LoginIdentifier), cancellationToken))
                .ToHttp(_ => TypedResults.NoContent()))
            .AllowAnonymous()
            .RequireRateLimiting(SessionEndpoints.SignInPolicy)
            .WithName("ForgotPassword");

        group.MapPost("/new", async (
                NewPasswordRequest request,
                IUseCase<ChooseNewPasswordCommand, Done> choose,
                CancellationToken cancellationToken) =>
            (await choose.HandleAsync(new ChooseNewPasswordCommand(request.UserId, request.Key, request.NewPassword), cancellationToken))
                .ToHttp(_ => TypedResults.NoContent()))
            .AllowAnonymous()
            .RequireRateLimiting(SessionEndpoints.SignInPolicy)
            .WithName("ChooseNewPassword");

        return endpoints;
    }
}
