using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The login and the password of an account, through ASP.NET Identity, which saves the same context.</summary>
public sealed class EfCredentialStore(PlatformDbContext db, UserManager<PlatformIdentityUser> users) : ICredentialStore
{
    public async Task<Result<Done>> ChangeLoginAsync(
        TenantId tenantId,
        Guid userId,
        LoginIdentifier login,
        CancellationToken cancellationToken)
    {
        var user = await AccountAsync(tenantId, userId, cancellationToken);
        user.EmployeeIdentifier = login.Value;
        user.NormalizedEmployeeIdentifier = login.NormalizedValue;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // neither the change nor its audit stays tracked
            db.ChangeTracker.Clear();
            return IdentityErrors.DuplicateLogin;
        }
        return Done.Success;
    }

    public async Task<Result<Done>> ResetPasswordAsync(
        TenantId tenantId,
        Guid userId,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await AccountAsync(tenantId, userId, cancellationToken);
        var resetToken = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, resetToken, newPassword);
        return result.Succeeded ? Done.Success : IdentityErrors.WeakPassword;
    }

    public async Task<Result<Done>> EndSessionsAndUnlockAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var user = await AccountAsync(tenantId, userId, cancellationToken);
        // the old sessions of that person stop being valid with the old password
        var result = await users.UpdateSecurityStampAsync(user);
        // one that is never locked has nothing to open, and Identity would refuse it
        if (result.Succeeded && user.LockoutEnabled) result = await users.SetLockoutEndDateAsync(user, null);
        if (result.Succeeded) result = await users.ResetAccessFailedCountAsync(user);
        return result.Succeeded ? Done.Success : IdentityErrors.UpdateFailed;
    }

    /// <summary>The account, tracked: the person was already found in the company by whoever asks.</summary>
    private Task<PlatformIdentityUser> AccountAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        db.People(tenantId.Value).SingleAsync(user => user.Id == userId, cancellationToken);
}
