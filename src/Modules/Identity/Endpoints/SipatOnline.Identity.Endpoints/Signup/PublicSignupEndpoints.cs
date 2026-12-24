using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Endpoints.Profile;

namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>
/// The public part of the signup: it answers only at the company's own address, to who has a key or, while the company
/// keeps that door open, to who asks at the login page. Nothing of it is kept by a cache along the way.
/// </summary>
public static class PublicSignupEndpoints
{
    public const string OpenPolicy = "signup-open";
    public const string RegisterPolicy = "signup-register";
    public const string StatusPolicy = "signup-status";

    public static IEndpointRouteBuilder MapPublicSignupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var open = endpoints.MapGroup("/api/signup").WithTags("Signup");
        // signing up closes with the company; the waiting screen of who already asked goes on
        open.MapGet("/available", async (HttpContext context, IUseCase<GetSignupAvailabilityQuery, SignupAvailability> available, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return (await available.HandleAsync(new GetSignupAvailabilityQuery(), cancellationToken)).ToHttp(result => TypedResults.Ok(result));
        }).AllowAnonymous().RequireRateLimiting(OpenPolicy).WhenCompanyCloses(StillAnswers.NoOne);

        open.MapPost("/open", async (SignupOpenRequest request, HttpContext context, IUseCase<OpenSignupQuery, SignupOpening> opening,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return (await opening.HandleAsync(new OpenSignupQuery(request.Key, request.Door), cancellationToken)).ToHttp(result => TypedResults.Ok(result));
        }).AllowAnonymous().RequireRateLimiting(OpenPolicy).WithMetadata(new RequestSizeLimitAttribute(4_096)).WhenCompanyCloses(StillAnswers.NoOne);

        open.MapPost("/register", async (SignupForm form, HttpContext context, IUseCase<RegisterSignupCommand, SignupReceipt> register,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var command = new RegisterSignupCommand(form.Key, form.Receipt, form.Name, form.Registration, form.Email, form.Phone, form.UnitId, form.SectorId,
                form.Password, form.PictureBase64, form.Door, context.Connection.RemoteIpAddress?.ToString() ?? "unknown");
            return (await register.HandleAsync(command, cancellationToken)).ToHttp(result => TypedResults.Ok(result));
        }).AllowAnonymous().RequireRateLimiting(RegisterPolicy).WithMetadata(new RequestSizeLimitAttribute(PictureRequestLimit.Bytes)).WhenCompanyCloses(StillAnswers.NoOne);

        // the waiting screen asks with the receipt its own device drew; nothing else says who it is
        open.MapPost("/status", async (SignupStatusRequest request, HttpContext context, IUseCase<GetSignupStatusQuery, SignupReceipt> status,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return (await status.HandleAsync(new GetSignupStatusQuery(request.Receipt), cancellationToken)).ToHttp(result => TypedResults.Ok(result));
        }).AllowAnonymous().RequireRateLimiting(StatusPolicy).WithMetadata(new RequestSizeLimitAttribute(4_096));

        return endpoints;
    }
}
