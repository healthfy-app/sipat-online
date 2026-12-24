using Microsoft.AspNetCore.Identity;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>
/// How every account is born, whatever the way it comes in (one by one, the operation, the first administrator, the
/// sheet or the signup): a technical user name made of its id, the login people type, the name, when it was created and
/// whether it has the access. The ones saved by <c>UserManager.CreateAsync</c> get the rest from it; the ones saved in
/// batch, with the password already hashed, get it from <see cref="Complete"/>.
/// </summary>
public static class NewAccountRow
{
    public static PlatformIdentityUser Of(
        Guid id,
        Guid? tenantId,
        string login,
        string normalizedLogin,
        string displayName,
        DateTimeOffset createdAt,
        bool isActive = true) =>
        new()
        {
            Id = id,
            UserName = $"account-{id:N}",
            TenantId = tenantId,
            EmployeeIdentifier = login,
            NormalizedEmployeeIdentifier = normalizedLogin,
            DisplayName = displayName,
            CreatedAt = createdAt,
            IsActive = isActive
        };

    /// <summary>The profiles an account of this role is given: whoever administers a company also takes its trainings.</summary>
    public static string[] RolesFor(string role) =>
        role is PlatformRoles.ClientAdmin ? [role, PlatformRoles.Participant] : [role];

    /// <summary>
    /// What <c>UserManager.CreateAsync</c> would fill in for an account saved in batch: the hash, the stamps, the
    /// normalized names and the lockout of new accounts.
    /// </summary>
    public static PlatformIdentityUser Complete(PlatformIdentityUser account, UserManager<PlatformIdentityUser> users, string passwordHash)
    {
        account.NormalizedUserName = users.NormalizeName(account.UserName);
        account.NormalizedEmail = users.NormalizeEmail(account.Email);
        account.PasswordHash = passwordHash;
        account.SecurityStamp = CompanyLevels.NewStamp();
        account.ConcurrencyStamp = Guid.NewGuid().ToString();
        account.LockoutEnabled = users.SupportsUserLockout && users.Options.Lockout.AllowedForNewUsers;
        return account;
    }

    /// <summary>Adds the account saved in batch, with its one profile, to what the context will save.</summary>
    public static void Add(PlatformDbContext db, PlatformIdentityUser account, Guid roleId)
    {
        db.Users.Add(account);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = account.Id, RoleId = roleId });
    }
}
