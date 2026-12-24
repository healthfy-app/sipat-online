using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Domain.Profile;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>
/// Keeps the picture of whoever is signed in (a JPEG up to 400 KB and 1024 px, cleaned of its metadata) and says which
/// version it is. Every change is written down.
/// </summary>
public sealed class SaveProfilePicture(
    ICurrentActor actor,
    IChangePace pace,
    IProfileStore store,
    AuditedChange audited,
    AuditLines lines,
    TimeProvider clock) : IUseCase<SaveProfilePictureCommand, SavedPicture>
{
    public async Task<Result<SavedPicture>> HandleAsync(SaveProfilePictureCommand command, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return Result<SavedPicture>.Failure(ProfileErrors.SignInToChangePicture);
        if (!pace.MayChange(userId)) return Result<SavedPicture>.Failure(ProfileErrors.PictureTooFast);
        if (Decoded(command.PictureBase64) is not { } sent) return Result<SavedPicture>.Failure(ProfileErrors.UnreadablePicture);
        if (JpegPicture.Clean(sent) is not { } picture) return Result<SavedPicture>.Failure(ProfileErrors.NotAJpeg);
        if (await store.AccountAsync(userId, cancellationToken) is not { } owner)
            return Result<SavedPicture>.Failure(ProfileErrors.SignInToChangePicture);

        var saved = new SavedPicture(userId, PictureVersion.Of(picture));
        var changedAt = clock.GetUtcNow();
        return await audited.RunAsync(
            async token =>
            {
                await store.KeepPictureAsync(userId, owner.TenantId, picture, saved.Version, changedAt, token);
                return Result<SavedPicture>.Success(saved);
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
