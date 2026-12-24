using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Whoever has just failed to sign in is someone waiting for the company, with the right password. With a wrong one
/// the answer is the same as for a login that does not exist.
/// </summary>
public sealed class PendingSignups(ITenantContext tenantContext, ISignupDirectory directory, IPasswordRules passwords) : IPendingSignups
{
    public async Task<bool> IsWaitingAsync(string? loginIdentifier, string? password, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || string.IsNullOrEmpty(password) || password.Length > SignupPassword.MaximumLength ||
            LoginIdentifier.Create(loginIdentifier) is not { IsSuccess: true } identifier) return false;
        var hash = await directory.WaitingPasswordHashAsync(tenant, identifier.Value.NormalizedValue, cancellationToken);
        return hash is not null && await passwords.MatchesAsync(hash, password, cancellationToken);
    }
}
