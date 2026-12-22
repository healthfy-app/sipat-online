using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Infrastructure.Tenancy;

/// <summary>
/// How many people a company may have with access, as it was sold. One person, one access: everyone active counts, whoever
/// administers it too, and an inactive person gives their place back. A company without a limit has as many as it wants.
/// Lowering the limit under what the company already has takes nobody's access away; it only lets nobody else in.
/// </summary>
public static class PeopleLimit
{
    public const string ErrorCode = CompanyPeopleLimit.ErrorCode;

    public static Task<int> CountAsync(PlatformDbContext db, Guid tenantId, CancellationToken token) =>
        db.People(tenantId).CountAsync(user => user.IsActive, token);

    /// <summary>The limit of the company and how many more people fit; null when it has no limit.</summary>
    public static async Task<(int Limit, int Room)?> RoomAsync(PlatformDbContext db, Guid tenantId, CancellationToken token)
    {
        var limit = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId).Select(item => item.MaxPeople).SingleOrDefaultAsync(token);
        return limit is { } maximum ? (maximum, CompanyPeopleLimit.Room(maximum, await CountAsync(db, tenantId, token))) : null;
    }

    /// <summary>
    /// Refuses when <paramref name="adding"/> more people do not fit. It runs inside the transaction that adds them and
    /// holds the company's row until it ends, so two people saving at the same time cannot both take the last place.
    /// </summary>
    /// <param name="told">Whether who is adding may know the numbers: they are the company's, not a unit's.</param>
    public static async Task<DomainError?> CheckAsync(PlatformDbContext db, Guid tenantId, int adding, CancellationToken token, bool told = true)
    {
        if (adding <= 0) return null;
        // a company without a limit does not wait in line
        if (!await db.Tenants.AnyAsync(item => item.Id == tenantId && item.MaxPeople != null, token)) return null;
        await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {tenantId} FOR UPDATE""", token);
        var limit = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId).Select(item => item.MaxPeople).SingleOrDefaultAsync(token);
        return limit is { } maximum ? CompanyPeopleLimit.Refusal(maximum, await CountAsync(db, tenantId, token), adding, told) : null;
    }

    public static string Message(int limit, int room, bool told = true) => CompanyPeopleLimit.Message(limit, room, told);
}
