using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>
/// A leaked link dies here, or the company writes a key of its own: the old key opens nothing from now on. Who signed up
/// by it stays. Without a key written, one is drawn.
/// </summary>
public sealed class ChangeSignupLinkKey(SignupLinkAccess access, ISignupLinkStore links, SignupLinkKeys keys, SignupLinkSaver saver)
    : IUseCase<ChangeSignupLinkKeyCommand, SignupLinkView>
{
    public async Task<Result<SignupLinkView>> HandleAsync(ChangeSignupLinkKeyCommand command, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(command.Id, cancellationToken);
        if (!found.IsSuccess) return Result<SignupLinkView>.Failure(found.Error);
        string? chosen = null;
        if (!string.IsNullOrWhiteSpace(command.Key))
        {
            chosen = SignupKey.Chosen(command.Key);
            if (chosen is null) return Result<SignupLinkView>.Failure(SignupLinkErrors.KeyInvalid);
            var hash = SignupKey.Hash(SignupKey.Normalize(chosen)!);
            if (await links.KeyTakenAsync(hash, command.Id, cancellationToken)) return Result<SignupLinkView>.Failure(SignupLinkErrors.KeyTaken);
        }

        return await saver.SaveKeyAsync(keys.WithKey(found.Value, chosen) with { Misses = 0 }, "signup.link.key_changed", cancellationToken);
    }
}
