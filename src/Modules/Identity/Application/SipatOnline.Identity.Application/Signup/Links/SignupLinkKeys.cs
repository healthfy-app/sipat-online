using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Gives a link a key, drawn or written by the company, kept by its hash and sealed for the company to see it again.</summary>
public sealed class SignupLinkKeys(ISignupKeySeal seal, TimeProvider clock)
{
    public SignupLinkRecord WithKey(SignupLinkRecord link, string? chosen = null)
    {
        var key = chosen ?? SignupKey.Generate();
        return link with { KeyHash = SignupKey.Hash(SignupKey.Normalize(key)!), KeySealed = seal.Seal(key), KeyChangedAt = clock.GetUtcNow() };
    }

    /// <summary>The key as the company sees it, or null when it can no longer be opened.</summary>
    public string? Shown(SignupLinkRecord link) => seal.Open(link.KeySealed) is { } key ? SignupKey.Shown(key) : null;
}
