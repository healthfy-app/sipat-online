using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>The session cookie of ASP.NET Identity. A wrong password counts toward the lockout of the account.</summary>
public sealed class AspNetUserSignInService(
    PlatformDbContext dbContext,
    UserManager<PlatformIdentityUser> userManager,
    SignInManager<PlatformIdentityUser> signInManager) : IUserSignInService
{
    public async Task<bool> SignInAsync(
        TenantId tenantId,
        string loginIdentifier,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var identifierResult = LoginIdentifier.Create(loginIdentifier);
        if (!identifierResult.IsSuccess || tenantId.IsEmpty)
        {
            return false;
        }

        var user = await dbContext.Users.SingleOrDefaultAsync(
            account => account.TenantId == tenantId.Value &&
                       account.NormalizedEmployeeIdentifier == identifierResult.Value.NormalizedValue,
            cancellationToken);
        return user is { IsActive: true } ? await PasswordOpensAsync(user, password) : Refused(password);
    }

    public async Task<bool> SignInOperatorAsync(string loginIdentifier, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var identifierResult = LoginIdentifier.Create(loginIdentifier);
        if (!identifierResult.IsSuccess)
        {
            return false;
        }

        var user = await dbContext.Users.SingleOrDefaultAsync(
            account => account.TenantId == null &&
                       account.NormalizedEmployeeIdentifier == identifierResult.Value.NormalizedValue,
            cancellationToken);
        return user is { IsActive: true } && await userManager.IsInRoleAsync(user, PlatformRoles.PlatformOperator)
            ? await PasswordOpensAsync(user, password)
            : Refused(password);
    }

    /// <summary>
    /// A login that is not there, or is turned off, takes as long to refuse as a wrong password: the password is checked
    /// against a hash of nothing. Answered at once, the time alone would tell which logins of a company exist.
    /// </summary>
    private bool Refused(string password)
    {
        var hasher = userManager.PasswordHasher;
        hasher.VerifyHashedPassword(Nobody, Decoy ??= hasher.HashPassword(Nobody, Guid.NewGuid().ToString("N")), password);
        return false;
    }

    private static readonly PlatformIdentityUser Nobody = new();
    private static string? Decoy;

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (await signInManager.ValidateSecurityStampAsync(signInManager.Context.User) is { } same)
        {
            await signInManager.RefreshSignInAsync(same);
        }
    }

    public Task SignOutAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return signInManager.SignOutAsync();
    }

    private async Task<bool> PasswordOpensAsync(PlatformIdentityUser user, string password) =>
        (await signInManager.PasswordSignInAsync(user, password, isPersistent: false, lockoutOnFailure: true)).Succeeded;
}
