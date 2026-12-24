using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Domain.Profile;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>
/// Keeps the picture of whoever is signed in (a JPEG up to 400 KB and 1024 px, cleaned of its metadata) and gives its
/// address. Every change is written down.
/// </summary>
public sealed class SaveProfilePicture(
    ICurrentActor actor,
    IChangePace pace,
    IProfileStore store,
    AuditedChange audited,
    AuditLines lines,
    TimeProvider clock) : IUseCase<SaveProfilePictureCommand, string>
{
    /// <summary>How much of the picture's hash names its version: the column holds 16.</summary>
    private const int VersionLength = 16;

    public async Task<Result<string>> HandleAsync(SaveProfilePictureCommand command, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return Result<string>.Failure(ProfileErrors.SignInToChangePicture);
        if (!pace.MayChange(userId)) return Result<string>.Failure(ProfileErrors.PictureTooFast);
        if (Decoded(command.PictureBase64) is not { } sent) return Result<string>.Failure(ProfileErrors.UnreadablePicture);
        if (JpegPicture.Clean(sent) is not { } picture) return Result<string>.Failure(ProfileErrors.NotAJpeg);
        if (await store.AccountAsync(userId, cancellationToken) is not { } owner)
            return Result<string>.Failure(ProfileErrors.SignInToChangePicture);

        var version = Convert.ToHexString(SHA256.HashData(picture)).ToLowerInvariant()[..VersionLength];
        var changedAt = clock.GetUtcNow();
        return await audited.RunAsync(
            async token =>
            {
                await store.KeepPictureAsync(userId, owner.TenantId, picture, version, changedAt, token);
                return Result<string>.Success(PictureAddress.Of(userId, version));
            },
            _ => lines.Account(ProfileAuditActions.PictureChanged, userId) with { OccurredAt = changedAt },
            cancellationToken);
    }

    /// <summary>The bytes the text carries, or null when it is not base64.</summary>
    private static byte[]? Decoded(string? base64)
    {
        try
        {
            return Convert.FromBase64String(base64 ?? string.Empty);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
