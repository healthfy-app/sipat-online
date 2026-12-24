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
        MapOwnProfile(endpoints.MapGroup("/api/profile").RequireAuthorization().WithTags("Profile"));
        MapPictureModeration(endpoints);
        MapPersonalData(endpoints);
        return endpoints;
    }

    private static void MapOwnProfile(RouteGroupBuilder profile)
    {
        profile.MapGet("", async (HttpContext context, IUseCase<GetMyProfileQuery, MyProfile> getProfile, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return (await getProfile.HandleAsync(new GetMyProfileQuery(), cancellationToken)).ToHttp(mine => TypedResults.Ok(MyProfileResponse.Of(mine)));
        });
        profile.MapGet("/picture/{userId:guid}", async (
            Guid userId,
            string? v,
            HttpContext context,
            IUseCase<ReadProfilePictureQuery, byte[]> readPicture,
            CancellationToken cancellationToken) =>
            (await readPicture.HandleAsync(new ReadProfilePictureQuery(userId), cancellationToken)).ToHttp(picture =>
            {
                context.Response.Headers.XContentTypeOptions = "nosniff";
                // a person's picture is never part of another site's page, and nothing inside it runs even when opened by itself
                context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
                context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
                VersionedFile.Cache(context, v);
                return TypedResults.File(picture, "image/jpeg");
            }))
            .HandsOver("image/jpeg");
        profile.MapPut("/picture", async (
                ProfilePictureRequest request,
                IUseCase<SaveProfilePictureCommand, SavedPicture> savePicture,
                CancellationToken cancellationToken) =>
            (await savePicture.HandleAsync(new SaveProfilePictureCommand(request.PictureBase64), cancellationToken))
                .ToHttp(saved => TypedResults.Ok(new ProfilePictureResponse(ProfilePictureAddress.Of(saved.UserId, saved.Version)))))
            .WithMetadata(new RequestSizeLimitAttribute(PictureRequestBytes));
        profile.MapDelete("/picture", async (IUseCase<RemoveProfilePictureCommand, Done> removePicture, CancellationToken cancellationToken) =>
            (await removePicture.HandleAsync(new RemoveProfilePictureCommand(null), cancellationToken)).ToHttp(_ => TypedResults.NoContent()));
        // the character of the library the person chose, which stands for them in the games ranking
        profile.MapPut("/avatar", async (
                ProfileAvatarRequest request,
                IUseCase<SaveProfileAvatarCommand, string> saveAvatar,
                CancellationToken cancellationToken) =>
            (await saveAvatar.HandleAsync(new SaveProfileAvatarCommand(request.Look), cancellationToken))
                .ToHttp(look => TypedResults.Ok(new ProfileAvatarResponse(look))));
    }

    /// <summary>Who administers the company (or their unit, or the operation inside it) takes down a picture that should not be there.</summary>
    private static void MapPictureModeration(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete("/api/admin/profile/pictures/{userId:guid}", async (
                Guid userId,
                IUseCase<RemoveProfilePictureCommand, Done> removePicture,
                CancellationToken cancellationToken) =>
            (await removePicture.HandleAsync(new RemoveProfilePictureCommand(userId), cancellationToken)).ToHttp(_ => TypedResults.NoContent()))
            .RequireAuthorization("ManageUnits")
            .WithTags("Profile");

    /// <summary>LGPD, art. 18: the person reads and keeps what the platform has about them.</summary>
    private static void MapPersonalData(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/privacy/my-data", async (
                HttpContext context,
                IUseCase<GetPersonalDataQuery, PersonalData> getData,
                CancellationToken cancellationToken) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return (await getData.HandleAsync(new GetPersonalDataQuery(), cancellationToken)).ToHttp(mine => TypedResults.Ok(mine));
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
                return (await getDocument.HandleAsync(new GetPersonalDataDocumentQuery(), cancellationToken))
                    .ToHttp(document => TypedResults.File(document, "application/pdf", "meus-dados-sipat-online.pdf"));
            })
            .HandsOver("application/pdf")
            .RequireAuthorization()
            .WithTags("Privacy");
    }
}
