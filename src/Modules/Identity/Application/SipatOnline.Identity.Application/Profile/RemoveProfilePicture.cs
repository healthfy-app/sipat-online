using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>
/// A person removes their own picture; who administers the company (or their unit) takes down the one of who they
/// moderate. Every removal is written down.
/// </summary>
public sealed class RemoveProfilePicture(UserAccess access, IProfileStore store, AuditedChange audited, AuditLines lines)
    : IUseCase<RemoveProfilePictureCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveProfilePictureCommand command, CancellationToken cancellationToken)
    {
        if (access.Me is not { } me) return ProfileErrors.SignInToRemovePicture;
        var target = command.UserId ?? me;
        if (await store.FindPictureAsync(target, cancellationToken) is not { } picture) return Done.Success;
        if (target != me && !await ModeratesAsync(picture, target, cancellationToken)) return ProfileErrors.NotYourPicture;

        return await audited.RunAsync(
            async token =>
            {
                await store.RemovePictureAsync(target, token);
                return Done.Success;
            },
            _ => lines.Account(target == me ? ProfileAuditActions.PictureRemoved : ProfileAuditActions.PictureTakenDown, target),
            cancellationToken);
    }

    /// <summary>Whether whoever asks administers the company of the picture, or the unit of its person.</summary>
    private async Task<bool> ModeratesAsync(ProfileOwner picture, Guid target, CancellationToken cancellationToken)
    {
        var reach = await access.ReachAsync(cancellationToken);
        if (!reach.Manages || access.Company() is not { IsSuccess: true } company || picture.TenantId != company.Value.Value) return false;
        return await store.ModeratesAsync(company.Value, reach, target, cancellationToken);
    }
}
