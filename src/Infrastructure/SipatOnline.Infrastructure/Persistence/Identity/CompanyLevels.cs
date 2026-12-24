using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>What each account of a company is: an administrator by its profile, a coordinator by the units it has.</summary>
public static class CompanyLevels
{
    private static readonly string Administrator = PlatformRoles.ClientAdmin.ToUpperInvariant();
    private static readonly string Participant = PlatformRoles.Participant.ToUpperInvariant();

    /// <summary>The people of a company: everyone of it is a collaborator, whoever administers it too.</summary>
    public static IQueryable<PlatformIdentityUser> People(this PlatformDbContext db, Guid tenant) =>
        db.Users.OfCompany(tenant).Where(user => db.UserRoles.Any(link => link.UserId == user.Id &&
            db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == Participant)));

    public static IQueryable<PlatformIdentityUser> OnlyAdministrators(this IQueryable<PlatformIdentityUser> users, PlatformDbContext db) =>
        users.Where(user => db.UserRoles.Any(link => link.UserId == user.Id &&
            db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == Administrator)));

    /// <summary>The level of each of these people. Who is in none of the levels above is a collaborator, and is not in the answer.</summary>
    public static async Task<IReadOnlyDictionary<Guid, CompanyLevel>> OfAsync(PlatformDbContext db, Guid tenant, IReadOnlyCollection<Guid> ids, CancellationToken token)
    {
        var levels = (await db.UnitCoordinators.AsNoTracking().OfCompany(tenant).Where(item => ids.Contains(item.UserId))
            .Select(item => item.UserId).Distinct().ToListAsync(token)).ToDictionary(id => id, _ => CompanyLevel.Coordinator);
        foreach (var id in await db.Users.AsNoTracking().OfCompany(tenant).Where(user => ids.Contains(user.Id)).OnlyAdministrators(db)
            .Select(user => user.Id).ToListAsync(token))
            levels[id] = CompanyLevel.Administrator;
        return levels;
    }

    /// <summary>Whose words, of these people, are theirs to moderate: anyone of the company, or only the collaborators of their units.</summary>
    public static async Task<IReadOnlySet<Guid>> ModeratedAsync(PlatformDbContext db, Guid tenant, CompanyReach reach, IReadOnlyCollection<Guid> ids, CancellationToken token)
    {
        var people = await db.Users.AsNoTracking().OfCompany(tenant).Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.UnitId }).ToListAsync(token);
        if (reach.WholeCompany) return people.Select(user => user.Id).ToHashSet();
        var levels = await OfAsync(db, tenant, ids, token);
        return people.Where(user => reach.Over(levels.GetValueOrDefault(user.Id), user.UnitId, self: false) == AccountPower.Account)
            .Select(user => user.Id).ToHashSet();
    }

    public static async Task<bool> MayModerateAsync(PlatformDbContext db, Guid tenant, CompanyReach reach, Guid userId, CancellationToken token) =>
        (await ModeratedAsync(db, tenant, reach, [userId], token)).Contains(userId);

    /// <summary>One change of administrators at a time in the company: two at once could leave it without any.</summary>
    public static Task LockCompanyAsync(PlatformDbContext db, Guid tenant, CancellationToken token) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {tenant} FOR UPDATE""", token);

    /// <summary>Whether someone active still administrates the company without these people.</summary>
    public static Task<bool> OthersAdministerAsync(PlatformDbContext db, Guid tenant, IReadOnlyCollection<Guid> leaving, CancellationToken token) =>
        db.Users.OfCompany(tenant).Where(user => user.IsActive && !leaving.Contains(user.Id)).OnlyAdministrators(db).AnyAsync(token);

    /// <summary>A new stamp: the sessions that carry the old one stop being accepted.</summary>
    public static string NewStamp() => Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(20));
}
