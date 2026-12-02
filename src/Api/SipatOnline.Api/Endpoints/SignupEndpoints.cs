using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Signup;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// The signup of a company's people, by its links or at its login page. The public part answers only at the company's own
/// address, to who has a key (it travels in the body, never in the address of a request, so it is in no log) or, while the
/// company keeps that door open, to who asks at the login page. The rest is for who administers the company (and the
/// operation inside it).
/// </summary>
public static class SignupEndpoints
{
    public const string OpenPolicy = "signup-open";
    public const string RegisterPolicy = "signup-register";
    public const string StatusPolicy = "signup-status";

    /// <summary>
    /// Flood guards per address, high on purpose and apart from the login's: a whole factory signs up, and then waits,
    /// behind one address. What keeps people out is not here: it is the key, the list and who approves.
    /// </summary>
    public static void AddPolicies(RateLimiterOptions options)
    {
        Add(OpenPolicy, 3_000);
        Add(RegisterPolicy, 1_200);
        Add(StatusPolicy, 15_000);

        void Add(string policy, int perMinute) => options.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    }

    public static IEndpointRouteBuilder MapSignupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var open = endpoints.MapGroup("/api/signup").WithTags("Signup");
        open.MapGet("/available", async (HttpContext context, SignupService signup, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(await signup.AvailableAsync(token));
        }).AllowAnonymous().RequireRateLimiting(OpenPolicy);

        open.MapPost("/open", async (SignupOpenRequest request, HttpContext context, SignupService signup, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var result = await signup.OpenAsync(request.Key, request.Door, token);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        }).AllowAnonymous().RequireRateLimiting(OpenPolicy).WithMetadata(new RequestSizeLimitAttribute(4_096));

        open.MapPost("/register", async (SignupForm form, HttpContext context, SignupService signup, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var result = await signup.RegisterAsync(form, context.Connection.RemoteIpAddress?.ToString() ?? "unknown", token);
            return result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);
        }).AllowAnonymous().RequireRateLimiting(RegisterPolicy).WithMetadata(new RequestSizeLimitAttribute(700_000));

        // the waiting screen asks with the receipt its own device drew; nothing else says who it is
        open.MapPost("/status", async (SignupStatusRequest request, HttpContext context, SignupService signup, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return await signup.StatusAsync(request.Receipt, token) is { } receipt ? Results.Ok(receipt) : Results.NotFound();
        }).AllowAnonymous().RequireRateLimiting(StatusPolicy).WithMetadata(new RequestSizeLimitAttribute(4_096));

        // beside the public part, and not under /api/admin, because an <img> cannot send which company the operation is in
        open.MapGet("/pictures/{id:guid}", async (Guid id, HttpContext context, SignupDeskService desk, CancellationToken token) =>
        {
            if (await desk.PictureAsync(id, token) is not { } picture) return Results.NotFound();
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers.CacheControl = "private, no-store";
            // never part of another site's page, and nothing inside it runs even when opened by itself
            context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
            context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
            return Results.File(picture, "image/jpeg");
        }).RequireAuthorization("ManageUnits");

        var admin = endpoints.MapGroup("/api/admin/signup").RequireAuthorization("ManageUnits").WithTags("Signup administration");
        admin.MapGet("", async (SignupLinkService links, CancellationToken token) => Answer(await links.DeskAsync(token)));
        admin.MapGet("/waiting", async (SignupDeskService desk, CancellationToken token) => Answer(await desk.WaitingAsync(token)));

        admin.MapPost("/links", async (SignupLinkChange change, SignupLinkService links, CancellationToken token) => Answer(await links.CreateAsync(change, token)));
        admin.MapPut("/links/{id:guid}", async (Guid id, SignupLinkChange change, SignupLinkService links, CancellationToken token) => Answer(await links.ChangeAsync(id, change, token)));
        admin.MapPost("/links/{id:guid}/key", async (Guid id, SignupKeyChange? change, SignupLinkService links, CancellationToken token) => Answer(await links.ChangeKeyAsync(id, change?.Key, token)));
        admin.MapPost("/links/{id:guid}/trust", async (Guid id, SignupLinkService links, CancellationToken token) => Answer(await links.TrustAsync(id, token)));
        admin.MapDelete("/links/{id:guid}", async (Guid id, SignupLinkService links, CancellationToken token) => Done(await links.RemoveAsync(id, token)));
        // the door of the login page: there is one, and it is only opened, closed, and told what to ask
        admin.MapPut("/door", async (SignupDoorChange change, SignupLinkService links, CancellationToken token) => Answer(await links.ChangeDoorAsync(change, token)))
            .RequireAuthorization("ManageCompany");

        admin.MapGet("/requests", async (Guid? unitId, bool? unplaced, Guid? linkId, string? q, int? offset, SignupDeskService desk, CancellationToken token) =>
            Answer(await desk.ListAsync(PeopleScope.Asked(unitId, unplaced), linkId, q, offset ?? 0, token)));
        admin.MapGet("/requests/clean", async (Guid? unitId, bool? unplaced, Guid? linkId, SignupDeskService desk, CancellationToken token) =>
        {
            var result = await desk.CleanIdsAsync(PeopleScope.Asked(unitId, unplaced), linkId, token);
            return result.IsSuccess ? Results.Ok(new { ids = result.Value }) : ToProblem(result.Error);
        });
        admin.MapPost("/requests/approve", async (SignupDecision decision, SignupDeskService desk, CancellationToken token) => Answer(await desk.ApproveAsync(decision, token)));
        admin.MapPost("/requests/refuse", async (SignupDecision decision, SignupDeskService desk, CancellationToken token) => Answer(await desk.RefuseAsync(decision, token)));
        // "não é da minha unidade": it stays with the administration only
        admin.MapPost("/requests/not-mine", async (SignupDecision decision, SignupDeskService desk, CancellationToken token) => Answer(await desk.NotMineAsync(decision, token)));
        admin.MapPut("/requests/{id:guid}", async (Guid id, SignupCorrection correction, SignupDeskService desk, CancellationToken token) => Done(await desk.CorrectAsync(id, correction, token)));

        var listed = admin.MapGroup("/roster").RequireAuthorization("ManageCompany");
        listed.MapGet("", async (string? q, bool? missing, int? offset, SignupRosterService roster, CancellationToken token) =>
            Answer(await roster.ListAsync(q, missing ?? false, offset ?? 0, token)));
        listed.MapPost("", async (SignupRosterRequest request, SignupRosterService roster, CancellationToken token) => Answer(await roster.AddAsync(request, token)));
        listed.MapDelete("/{id:guid}", async (Guid id, SignupRosterService roster, CancellationToken token) => Done(await roster.RemoveAsync(id, token)));
        listed.MapDelete("", async (SignupRosterService roster, CancellationToken token) =>
        {
            var result = await roster.ClearAsync(token);
            return result.IsSuccess ? Results.Ok(new { removed = result.Value }) : ToProblem(result.Error);
        });

        return endpoints;
    }

    private static IResult Answer<T>(Result<T> result) where T : notnull => result.IsSuccess ? Results.Ok(result.Value) : ToProblem(result.Error);

    private static IResult Done(Result<bool> result) => result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);

    private static IResult ToProblem(DomainError error) => Results.Problem(
        statusCode: error.Code switch
        {
            "identity.forbidden" or "signup.forbidden" or "signup.roster.unknown" => StatusCodes.Status403Forbidden,
            "signup.link.unknown" or "signup.link.not_found" or "signup.request.not_found" or "signup.roster.not_found" => StatusCodes.Status404NotFound,
            "signup.link.closed" or "signup.link.expired" or "signup.door.closed" => StatusCodes.Status410Gone,
            "signup.link.full" or "signup.door.full" or "signup.person.exists" or "signup.person.waiting" or "signup.conflict" or PeopleLimit.ErrorCode => StatusCodes.Status409Conflict,
            "signup.too_many" or "signup.busy" => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status400BadRequest
        },
        title: error.Code,
        detail: error.Message,
        extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}

public sealed record SignupOpenRequest(string? Key, bool Door = false);

public sealed record SignupStatusRequest(string? Receipt);
