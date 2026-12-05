using Microsoft.AspNetCore.Mvc;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// The profile of whoever is signed in: who they are, their picture, and everything the platform keeps about them.
/// It is the person's own, whatever else the company has on (the chat, the comments).
/// </summary>
public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var profile = endpoints.MapGroup("/api/profile").RequireAuthorization().WithTags("Profile");
        profile.MapGet("", async (HttpContext context, ProfileService service, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return await service.MineAsync(token) is { } mine ? Results.Ok(mine) : Results.Unauthorized();
        });
        profile.MapGet("/picture/{userId:guid}", async (Guid userId, string? v, HttpContext context, ProfilePictureService pictures, CancellationToken token) =>
        {
            if (await pictures.ReadAsync(userId, token) is not { } data) return Results.NotFound();
            context.Response.Headers.XContentTypeOptions = "nosniff";
            // a person's picture is never part of another site's page, and nothing inside it runs even when opened by itself
            context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
            context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
            return VersionedPicture.File(context, v, data, "image/jpeg", light: false);
        });
        profile.MapPut("/picture", async (ProfilePictureRequest request, ProfilePictureService pictures, CancellationToken token) =>
        {
            var result = await pictures.SaveAsync(request.PictureBase64, token);
            return result.IsSuccess ? Results.Ok(new { picture = result.Value }) : ToProblem(result.Error);
        }).WithMetadata(new RequestSizeLimitAttribute(700_000));
        profile.MapDelete("/picture", async (ProfilePictureService pictures, CancellationToken token) => Done(await pictures.RemoveAsync(null, token)));
        // the character of the library the person chose, which stands for them in the games ranking
        profile.MapPut("/avatar", async (ProfileAvatarRequest request, ProfileAvatarService avatars, CancellationToken token) =>
        {
            var result = await avatars.SaveAsync(request.Look, token);
            return result.IsSuccess ? Results.Ok(new { avatar = result.Value }) : ToProblem(result.Error);
        });

        // who administers the company (or their unit, or the operation inside it) takes down a picture that should not be there
        endpoints.MapDelete("/api/admin/profile/pictures/{userId:guid}", async (Guid userId, ProfilePictureService pictures, CancellationToken token) =>
            Done(await pictures.RemoveAsync(userId, token))).RequireAuthorization("ManageUnits").WithTags("Profile");

        // LGPD, art. 18: the person reads and keeps what the platform has about them
        endpoints.MapGet("/api/privacy/my-data", async (HttpContext context, PersonalDataService data, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return await data.MineAsync(token) is { } mine ? Results.Ok(mine) : Results.Unauthorized();
        }).RequireAuthorization().WithTags("Privacy");

        // the same, as a document to read: made for the download and kept nowhere
        endpoints.MapGet("/api/privacy/my-data.pdf", async (HttpContext context, PersonalDataService data, CancellationToken token) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return await data.MineAsync(token) is { } mine
                ? Results.File(PersonalDataPdf.Render(mine), "application/pdf", "meus-dados-sipat-online.pdf")
                : Results.Unauthorized();
        }).RequireAuthorization().WithTags("Privacy");

        return endpoints;
    }

    private static IResult Done(Result<bool> result) => result.IsSuccess ? Results.NoContent() : ToProblem(result.Error);

    private static IResult ToProblem(DomainError error) => Results.Problem(
        statusCode: error.Code switch
        {
            "picture.forbidden" or "avatar.forbidden" => StatusCodes.Status403Forbidden,
            "picture.too_fast" or "avatar.too_fast" => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status400BadRequest
        },
        title: error.Code,
        detail: error.Message,
        extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}

public sealed record ProfilePictureRequest(string? PictureBase64);
public sealed record ProfileAvatarRequest(string? Look);
