using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Api.Endpoints;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/identity")
            .WithTags("Identity");

        group.MapGet("/antiforgery", (IAntiforgery antiforgery, HttpContext context) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new AntiforgeryTokenResponse(tokens.RequestToken));
        })
        .AllowAnonymous()
        .WithName("GetAntiforgeryToken");

        group.MapGet("/session", async (
            HttpContext context,
            UserManager<PlatformIdentityUser> userManager,
            SignInManager<PlatformIdentityUser> signInManager,
            UnitCoordination coordination,
            ITenantContext tenantContext,
            IPlatformCourseVideoStorage videoStorage,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userId, out var id))
            {
                return Results.Unauthorized();
            }

            var user = await userManager.FindByIdAsync(id.ToString("D"));
            if (user is null ||
                !user.IsActive ||
                user.TenantId is not { } userTenantId ||
                tenantContext.CurrentTenantId?.Value != userTenantId)
            {
                return Results.Unauthorized();
            }

            var roles = await userManager.GetRolesAsync(user);
            IReadOnlyList<CoordinatedUnit> units = roles.Contains(PlatformRoles.ClientAdmin) ? [] : await coordination.UnitsOfAsync(userTenantId, user.Id, cancellationToken);
            var reach = roles.Contains(PlatformRoles.ClientAdmin) ? CompanyReach.Administrator : CompanyReach.Coordinator(units.Select(unit => unit.Id));
            // a level given or taken since they signed in: the cookie follows now, so what this answer says they may do, they
            // may. One whose stamp changed is ending, and stays as it is
            if ((context.User.IsInRole(PlatformRoles.ClientAdmin) != (reach.Level == CompanyLevel.Administrator) ||
                    context.User.IsInRole(PlatformRoles.Coordinator) != (reach.Level == CompanyLevel.Coordinator)) &&
                await signInManager.ValidateSecurityStampAsync(context.User) is { } same)
            {
                await signInManager.RefreshSignInAsync(same);
            }

            return Results.Ok(new IdentitySessionResponse(
                user.Id,
                user.EmployeeIdentifier,
                user.DisplayName,
                reach.Level,
                units,
                SessionCan.Of(reach, learns: roles.Contains(PlatformRoles.Participant)),
                VideoRelay.StorageOrigin(videoStorage),
                roles.ToArray()));
        })
        .RequireAuthorization()
        .WithName("GetIdentitySession");

        group.MapPost("/login", async (
            LoginRequest request,
            HttpContext context,
            UserApplicationService userService,
            LoginAttemptLimiter limiter,
            SipatOnline.Infrastructure.Signup.SignupService signup,
            CancellationToken cancellationToken) =>
        {
            if (!await limiter.TryAcquireAsync(context, request.LoginIdentifier, cancellationToken))
            {
                return LoginAttemptLimiter.TooManyAttempts();
            }

            var result = await userService.SignInAsync(
                request.LoginIdentifier,
                request.Password,
                cancellationToken);
            if (!result.IsSuccess || !result.Value)
            {
                // someone who signed up by the company's link and comes back before being let in: told only with the right password
                if (await signup.IsWaitingAsync(request.LoginIdentifier, request.Password, cancellationToken))
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Cadastro aguardando liberação.",
                        detail: "Seu cadastro está aguardando a sua empresa liberar. Tente de novo mais tarde.");
                }

                return Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Não foi possível autenticar.",
                    detail: "Login ou senha inválidos.");
            }

            return Results.NoContent();
        })
        .AllowAnonymous()
        .RequireRateLimiting("identity-auth")
        .WithName("SignIn");

        group.MapPost("/logout", async (
            HttpContext context,
            UserApplicationService userService,
            CancellationToken cancellationToken) =>
        {
            await userService.SignOutAsync(cancellationToken);
            return Results.NoContent();
        })
        .RequireAuthorization()
        .WithName("SignOut");

        return endpoints;
    }

}

public sealed record LoginRequest(string? LoginIdentifier, string? Password);

public sealed record AntiforgeryTokenResponse(string? RequestToken);

/// <param name="Coordinates">The units they coordinate; none for who reaches the whole company, or nobody's.</param>
/// <param name="VideoStorageOrigin">Where the video files come from (see <see cref="VideoRelay.StorageOrigin"/>); null when the API serves them.</param>
/// <param name="Roles">Read only by a tab left open on the version before the levels (1.16), which signs in with them; out in the next version.</param>
public sealed record IdentitySessionResponse(
    Guid Id,
    string LoginIdentifier,
    string DisplayName,
    CompanyLevel Level,
    IReadOnlyList<CoordinatedUnit> Coordinates,
    SessionCan Can,
    string? VideoStorageOrigin = null,
    IReadOnlyList<string>? Roles = null);

/// <summary>What whoever signed in may do. The pages ask this, and know nothing of levels.</summary>
/// <param name="Learn">Takes the trainings.</param>
/// <param name="Manage">Administrates the company, or at least one unit of it.</param>
/// <param name="WholeCompany">Administrates the whole of it.</param>
/// <param name="Delegate">Chooses who coordinates each unit.</param>
/// <param name="Operate">Is of SIPAT Online: chooses the administrators of every company.</param>
public sealed record SessionCan(bool Learn, bool Manage, bool WholeCompany, bool Delegate, bool Operate)
{
    public static SessionCan Of(CompanyReach reach, bool learns) =>
        new(learns, reach.Manages, reach.WholeCompany, reach.WholeCompany, reach.Level == CompanyLevel.Operation);
}

/// <summary><c>Level</c> and <c>Power</c> (what whoever asked may do about them) come in the lists; null in the answer of a change.</summary>
public sealed record UserResponse(
    Guid Id,
    string LoginIdentifier,
    string DisplayName,
    bool IsActive,
    CompanyLevel? Level = null,
    AccountPower? Power = null);

public sealed record ChangeUserStatusRequest(bool IsActive);
