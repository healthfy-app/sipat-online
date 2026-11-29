using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Infrastructure.Tenancy;

/// <summary>
/// How many people a company may have with access, as it was sold. Only active participants count: administrators do
/// not, and an inactive person gives their place back. A company without a limit has as many as it wants. Lowering the
/// limit under what the company already has takes nobody's access away; it only lets nobody else in.
/// </summary>
public static class PeopleLimit
{
    public const int Maximum = 1_000_000;
    public const string ErrorCode = "tenant.people_limit.reached";

    public static Task<int> CountAsync(PlatformDbContext db, Guid tenantId, CancellationToken token)
    {
        var participant = PlatformRoles.Participant.ToUpperInvariant();
        return db.Users.Where(user => user.TenantId == tenantId && user.IsActive && db.UserRoles.Any(link => link.UserId == user.Id &&
                db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == participant)))
            .WithoutAdmins(db).CountAsync(token);
    }

    /// <summary>The limit of the company and how many more people fit; null when it has no limit.</summary>
    public static async Task<(int Limit, int Room)?> RoomAsync(PlatformDbContext db, Guid tenantId, CancellationToken token)
    {
        var limit = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId).Select(item => item.MaxPeople).SingleOrDefaultAsync(token);
        return limit is { } maximum ? (maximum, Math.Max(0, maximum - await CountAsync(db, tenantId, token))) : null;
    }

    /// <summary>
    /// Refuses when <paramref name="adding"/> more people do not fit. It runs inside the transaction that adds them and
    /// holds the company's row until it ends, so two people saving at the same time cannot both take the last place.
    /// </summary>
    public static async Task<DomainError?> CheckAsync(PlatformDbContext db, Guid tenantId, int adding, CancellationToken token)
    {
        if (adding <= 0) return null;
        // a company without a limit does not wait in line
        if (!await db.Tenants.AnyAsync(item => item.Id == tenantId && item.MaxPeople != null, token)) return null;
        await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {tenantId} FOR UPDATE""", token);
        return await RoomAsync(db, tenantId, token) is { } seats && adding > seats.Room
            ? new DomainError(ErrorCode, Message(seats.Limit, seats.Room)) : null;
    }

    public static string Message(int limit, int room) => room == 0
        ? $"A empresa chegou ao limite de {Text(limit)} acessos contratados. Inative alguém ou fale com a SIPAT Online para aumentar."
        : $"Só {(room == 1 ? "resta 1 acesso" : $"restam {Text(room)} acessos")} dos {Text(limit)} contratados. Inative alguém ou fale com a SIPAT Online para aumentar.";

    private static string Text(int value) => value.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
}
