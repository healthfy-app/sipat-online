using Microsoft.AspNetCore.Identity;
using SipatOnline.Identity.Infrastructure.Security;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>The password of who is signed in, checked as the login checks it: wrong ones count, and too many of them lock the account.</summary>
public sealed class IdentityOperatorPassword(UserManager<PlatformIdentityUser> users, SignInManager<PlatformIdentityUser> signIn) : IOperatorPassword
{
    public async Task<bool> IsRightAsync(string? userId, string? password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(password) || await users.FindByIdAsync(userId) is not { } user) return false;
        return (await PasswordTurns.TakeAsync(() => signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true), cancellationToken)).Succeeded;
    }
}
