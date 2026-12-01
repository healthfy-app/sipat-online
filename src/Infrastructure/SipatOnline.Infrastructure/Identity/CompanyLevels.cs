using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>What each account of a company is: an administrator by its profile, a coordinator by the units it has.</summary>
internal static class CompanyLevels
{
    private static readonly string Administrator = PlatformRoles.ClientAdmin.ToUpperInvariant();
    private static readonly string Participant = PlatformRoles.Participant.ToUpperInvariant();

    /// <summary>The people of a company: everyone of it is a collaborator, whoever administers it too.</summary>
    public static IQueryable<PlatformIdentityUser> People(this PlatformDbContext db, Guid tenant) =>
        db.Users.Where(user => user.TenantId == tenant && db.UserRoles.Any(link => link.UserId == user.Id &&
            db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == Participant)));

    public static IQueryable<PlatformIdentityUser> OnlyAdministrators(this IQueryable<PlatformIdentityUser> users, PlatformDbContext db) =>
        users.Where(user => db.UserRoles.Any(link => link.UserId == user.Id &&
            db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == Administrator)));

    /// <summary>The level of each of these people. Who is in none of the levels above is a collaborator, and is not in the answer.</summary>
    public static async Task<IReadOnlyDictionary<Guid, CompanyLevel>> OfAsync(PlatformDbContext db, Guid tenant, IReadOnlyCollection<Guid> ids, CancellationToken token)
    {
        var levels = (await db.UnitCoordinators.AsNoTracking().Where(item => item.TenantId == tenant && ids.Contains(item.UserId))
            .Select(item => item.UserId).Distinct().ToListAsync(token)).ToDictionary(id => id, _ => CompanyLevel.Coordinator);
        foreach (var id in await db.Users.AsNoTracking().Where(user => user.TenantId == tenant && ids.Contains(user.Id)).OnlyAdministrators(db)
            .Select(user => user.Id).ToListAsync(token))
            levels[id] = CompanyLevel.Administrator;
        return levels;
    }

    /// <summary>Whether someone's words are theirs to moderate: of the company, or a collaborator of their units.</summary>
    public static async Task<bool> MayModerateAsync(PlatformDbContext db, Guid tenant, CompanyReach reach, Guid userId, CancellationToken token)
    {
        var person = await db.Users.AsNoTracking().Where(user => user.Id == userId && user.TenantId == tenant).Select(user => new { user.UnitId }).SingleOrDefaultAsync(token);
        if (person is null) return false;
        return reach.WholeCompany ||
            reach.Over((await OfAsync(db, tenant, [userId], token)).GetValueOrDefault(userId), person.UnitId, self: false) == AccountPower.Account;
    }

    /// <summary>One change of administrators at a time in the company: two at once could leave it without any.</summary>
    public static Task LockCompanyAsync(PlatformDbContext db, Guid tenant, CancellationToken token) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {tenant} FOR UPDATE""", token);

    /// <summary>Whether someone active still administrates the company without these people.</summary>
    public static Task<bool> OthersAdministerAsync(PlatformDbContext db, Guid tenant, IReadOnlyCollection<Guid> leaving, CancellationToken token) =>
        db.Users.Where(user => user.TenantId == tenant && user.IsActive && !leaving.Contains(user.Id)).OnlyAdministrators(db).AnyAsync(token);

    /// <summary>A new stamp: the sessions that carry the old one stop being accepted.</summary>
    public static string NewStamp() => Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(20));
}
