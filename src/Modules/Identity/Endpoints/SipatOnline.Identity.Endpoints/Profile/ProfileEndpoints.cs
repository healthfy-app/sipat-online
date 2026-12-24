using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Contracts;

namespace SipatOnline.Identity.Endpoints.Profile;

/// <summary>
/// The profile of whoever is signed in: who they are, their picture, their character and everything the platform keeps
/// about them. It is the person's own, whatever else the company has on (the chat, the comments).
/// </summary>
public static class ProfileEndpoints
{
    /// <summary>A JPEG of up to 400 KB in base64, with room for the rest of the request.</summary>
    private const long PictureRequestBytes = 700_000;

    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var profile = endpoints.MapGroup("/api/profile").RequireAuthorization().WithTags("Profile");
        profile.MapGet("", async (HttpContext context, IUseCase<GetMyProfileQuery, MyProfile> getProfile, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var mine = await getProfile.HandleAsync(new GetMyProfileQuery(), cancellationToken);
            return mine.IsSuccess ? Results.Ok(MyProfileResponse.Of(mine.Value)) : Results.Unauthorized();
        });
        profile.MapGet("/picture/{userId:guid}", async (
            Guid userId,
            string? v,
            HttpContext context,
            IUseCase<ReadProfilePictureQuery, byte[]> readPicture,
            CancellationToken cancellationToken) =>
        {
            var picture = await readPicture.HandleAsync(new ReadProfilePictureQuery(userId), cancellationToken);
            if (!picture.IsSuccess) return Results.NotFound();
            context.Response.Headers.XContentTypeOptions = "nosniff";
            // a person's picture is never part of another site's page, and nothing inside it runs even when opened by itself
            context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
            context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
            VersionedFile.Cache(context, v);
            return Results.File(picture.Value, "image/jpeg");
        });
        profile.MapPut("/picture", async (
                ProfilePictureRequest request,
                IUseCase<SaveProfilePictureCommand, SavedPicture> savePicture,
                CancellationToken cancellationToken) =>
            (await savePicture.HandleAsync(new SaveProfilePictureCommand(request.PictureBase64), cancellationToken))
                .ToHttp(saved => Results.Ok(new { picture = ProfilePictureAddress.Of(saved.UserId, saved.Version) })))
            .WithMetadata(new RequestSizeLimitAttribute(PictureRequestBytes));
        profile.MapDelete("/picture", async (IUseCase<RemoveProfilePictureCommand, Done> removePicture, CancellationToken cancellationToken) =>
            (await removePicture.HandleAsync(new RemoveProfilePictureCommand(null), cancellationToken)).ToHttp(_ => Results.NoContent()));
        // the character of the library the person chose, which stands for them in the games ranking
        profile.MapPut("/avatar", async (
                ProfileAvatarRequest request,
                IUseCase<SaveProfileAvatarCommand, string> saveAvatar,
                CancellationToken cancellationToken) =>
            (await saveAvatar.HandleAsync(new SaveProfileAvatarCommand(request.Look), cancellationToken))
                .ToHttp(look => Results.Ok(new { avatar = look })));

        // who administers the company (or their unit, or the operation inside it) takes down a picture that should not be there
        endpoints.MapDelete("/api/admin/profile/pictures/{userId:guid}", async (
                Guid userId,
                IUseCase<RemoveProfilePictureCommand, Done> removePicture,
                CancellationToken cancellationToken) =>
            (await removePicture.HandleAsync(new RemoveProfilePictureCommand(userId), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .RequireAuthorization("ManageUnits")
            .WithTags("Profile");

        // LGPD, art. 18: the person reads and keeps what the platform has about them
        endpoints.MapGet("/api/privacy/my-data", async (
                HttpContext context,
                IUseCase<GetPersonalDataQuery, PersonalData> getData,
                CancellationToken cancellationToken) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                var mine = await getData.HandleAsync(new GetPersonalDataQuery(), cancellationToken);
                return mine.IsSuccess ? Results.Ok(mine.Value) : Results.Unauthorized();
            })
            .RequireAuthorization()
            .WithTags("Privacy");

        // the same, as a document to read: made for the download and kept nowhere
        endpoints.MapGet("/api/privacy/my-data.pdf", async (
                HttpContext context,
                IUseCase<GetPersonalDataDocumentQuery, byte[]> getDocument,
                CancellationToken cancellationToken) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                var document = await getDocument.HandleAsync(new GetPersonalDataDocumentQuery(), cancellationToken);
                return document.IsSuccess
                    ? Results.File(document.Value, "application/pdf", "meus-dados-sipat-online.pdf")
                    : Results.Unauthorized();
            })
            .RequireAuthorization()
            .WithTags("Privacy");

        return endpoints;
    }
}
