using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>
/// The recovery of a password through ASP.NET Identity: the key of the link is its password-reset token, which is signed for
/// one account, lasts as long as the token provider says and stops opening once the password changes.
/// </summary>
public sealed class EfPasswordRecoveryStore(PlatformDbContext db, UserManager<PlatformIdentityUser> users) : IPasswordRecoveryStore
{
    private const string InvalidToken = "InvalidToken";

    public async Task<RecoveryAccount?> FindAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken)
    {
        var identifier = LoginIdentifier.Create(loginIdentifier);
        if (!identifier.IsSuccess) return null;
        var login = identifier.Value.NormalizedValue;
        var found = await db.People(tenantId.Value)
            .Where(user => user.IsActive && user.NormalizedEmployeeIdentifier == login)
            .Select(user => new { user.Id, user.Email, user.EmployeeIdentifier })
            .SingleOrDefaultAsync(cancellationToken);
        if (found is null) return null;
        var administrator = await db.People(tenantId.Value).OnlyAdministrators(db).AnyAsync(user => user.Id == found.Id, cancellationToken);
        return new RecoveryAccount(found.Id, RecoveryAddress.Of(found.Email, found.EmployeeIdentifier) is not null, administrator);
    }

    public async Task<Result<bool>> RedeemAsync(TenantId tenantId, Guid userId, string key, string newPassword, CancellationToken cancellationToken)
    {
        var user = await db.People(tenantId.Value).SingleOrDefaultAsync(account => account.Id == userId && account.IsActive, cancellationToken);
        if (user is null) return Result<bool>.Failure(IdentityErrors.RecoveryLinkSpent);
        var result = await users.ResetPasswordAsync(user, key, newPassword);
        if (result.Succeeded) return Result<bool>.Success(true);
        return Result<bool>.Failure(result.Errors.Any(error => error.Code == InvalidToken) ? IdentityErrors.RecoveryLinkSpent : IdentityErrors.WeakPassword);
    }
}
