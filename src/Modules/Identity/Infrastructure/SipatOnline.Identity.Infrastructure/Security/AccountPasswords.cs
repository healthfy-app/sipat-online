using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>
/// The passwords another module asks about: the platform's own rules (<see cref="IPasswordRules"/>), and ASP.NET Identity's
/// password-reset token, which works once and for <see cref="PasswordRecoveryOptions.LinkLifetime"/>.
/// </summary>
public sealed class AccountPasswords(UserManager<PlatformIdentityUser> users, IPasswordRules rules, IOptions<PasswordRecoveryOptions> options) : IAccountPasswords
{
    public async Task<bool> AcceptsAsync(string? password) =>
        password is { Length: > 0 and <= SignupPassword.MaximumLength } && await rules.AcceptsAsync(password);

    public async Task<PasswordReset?> StartResetAsync(Guid accountId)
    {
        // whoever asks may be a queue, which has no company: the account says which one it is of
        var user = await users.FindByIdAsync(accountId.ToString("D"));
        if (user is not { IsActive: true, TenantId: { } company } || RecoveryAddress.Of(user.Email, user.EmployeeIdentifier) is not { } email) return null;
        return new PasswordReset(user.Id, company, user.DisplayName, email, await users.GeneratePasswordResetTokenAsync(user), options.Value.LinkLifetime);
    }
}
