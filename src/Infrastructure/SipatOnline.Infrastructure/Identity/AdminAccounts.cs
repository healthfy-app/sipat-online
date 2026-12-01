using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>
/// A company admin also takes the trainings, so it has the Participant role too; the HR sheet, the profile and the
/// password reset still only ever touch the employees, never an admin.
/// </summary>
internal static class AdminAccounts
{
    private static readonly string[] AdminRoles =
        [PlatformRoles.ClientAdmin.ToUpperInvariant(), PlatformRoles.SuperAdmin.ToUpperInvariant()];

    public static IQueryable<PlatformIdentityUser> WithoutAdmins(this IQueryable<PlatformIdentityUser> users, PlatformDbContext db) =>
        users.Where(user => !db.UserRoles.Any(link => link.UserId == user.Id &&
            db.Roles.Any(role => role.Id == link.RoleId && AdminRoles.Contains(role.NormalizedName!))));

    public static IQueryable<PlatformIdentityUser> OnlyAdmins(this IQueryable<PlatformIdentityUser> users, PlatformDbContext db) =>
        users.Where(user => db.UserRoles.Any(link => link.UserId == user.Id &&
            db.Roles.Any(role => role.Id == link.RoleId && AdminRoles.Contains(role.NormalizedName!))));

    /// <summary>One change of administrators at a time in the company: two at once could leave it without any.</summary>
    public static Task LockCompanyAsync(PlatformDbContext db, Guid tenant, CancellationToken token) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {tenant} FOR UPDATE""", token);

    /// <summary>Whether someone active still administrates the company without these people.</summary>
    public static Task<bool> OthersAdministerAsync(PlatformDbContext db, Guid tenant, Guid[] leaving, CancellationToken token) =>
        db.Users.Where(user => user.TenantId == tenant && user.IsActive && !leaving.Contains(user.Id)).OnlyAdmins(db).AnyAsync(token);

    public static Task<List<Guid>> AdminIdsAsync(PlatformDbContext db, Guid tenant, CancellationToken token) =>
        db.UserRoles.Where(link => db.Users.Any(user => user.Id == link.UserId && user.TenantId == tenant) &&
                db.Roles.Any(role => role.Id == link.RoleId && AdminRoles.Contains(role.NormalizedName!)))
            .Select(link => link.UserId).Distinct().ToListAsync(token);
}
