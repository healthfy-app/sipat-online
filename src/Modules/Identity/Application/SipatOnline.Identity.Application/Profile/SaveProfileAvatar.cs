using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>The character whoever is signed in chose for themselves: it stands for them in the games ranking.</summary>
public sealed class SaveProfileAvatar(ICurrentActor actor, IChangePace pace, IProfileStore store, TimeProvider clock)
    : IUseCase<SaveProfileAvatarCommand, string>
{
    public async Task<Result<string>> HandleAsync(SaveProfileAvatarCommand command, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return Result<string>.Failure(ProfileErrors.SignInToChangeAvatar);
        if (!AvatarLooks.IsLook(command.Look)) return Result<string>.Failure(ProfileErrors.UnknownLook);
        if (!pace.MayChange(userId)) return Result<string>.Failure(ProfileErrors.AvatarTooFast);
        if (await store.AccountAsync(userId, cancellationToken) is not { } owner)
            return Result<string>.Failure(ProfileErrors.SignInToChangeAvatar);

        await store.KeepAvatarAsync(userId, owner.TenantId, command.Look!, clock.GetUtcNow(), cancellationToken);
        await store.SaveAsync(cancellationToken);
        return Result<string>.Success(command.Look!);
    }
}
