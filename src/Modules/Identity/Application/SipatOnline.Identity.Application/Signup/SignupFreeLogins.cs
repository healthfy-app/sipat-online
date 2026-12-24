using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>A login made from the name that nobody of the company, and nobody waiting, has: maria.souza, maria.souza2.</summary>
public sealed class SignupFreeLogins(ISignupEntryStore store)
{
    /// <param name="given">The ones given a moment ago, that are not saved yet.</param>
    public async Task<LoginIdentifier> ForAsync(TenantId tenant, string name, IEnumerable<string> given, CancellationToken cancellationToken)
    {
        var prefix = LoginIdentifier.Create(GeneratedLogin.Stem(name)).Value.NormalizedValue;
        var taken = await store.LoginsTakenAsync(tenant, prefix, cancellationToken);
        taken.UnionWith(given);
        return LoginIdentifier.Create(GeneratedLogin.For(name, taken)).Value;
    }
}
