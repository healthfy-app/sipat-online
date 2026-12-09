using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>
/// What the services outside the Identity module still need of the coordination: taking it from people who lose the
/// access or become administrators, and the units someone coordinates. Giving and taking units, and the team, are the
/// module's use cases (<c>SetCoordination</c>, <c>DelegateCoordination</c> and <c>GetCompanyTeam</c>).
/// </summary>
public sealed class UnitCoordination(PlatformDbContext db, ICurrentActor actor, IAuditTrail audit, TimeProvider clock)
{
    /// <summary>Takes the coordination from people who lose the access or become administrators. The caller saves it with that.</summary>
    public async Task RevokeAsync(Guid tenant, IReadOnlyCollection<Guid> userIds, CancellationToken token)
    {
        var rows = await db.UnitCoordinators.Where(item => item.TenantId == tenant && userIds.Contains(item.UserId)).ToListAsync(token);
        if (rows.Count == 0) return;
        db.UnitCoordinators.RemoveRange(rows);
        foreach (var row in rows)
            await audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", new TenantId(tenant), UserAuditActions.CoordinationRemoved, "user",
                $"{row.UserId:D}:{row.UnitId:D}", clock.GetUtcNow()), token);
    }

    /// <summary>The units someone coordinates, by name.</summary>
    public async Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(Guid tenant, Guid userId, CancellationToken token) =>
        await (from item in db.UnitCoordinators.AsNoTracking()
               join unit in db.CompanyUnits.AsNoTracking() on item.UnitId equals unit.Id
               where item.TenantId == tenant && item.UserId == userId
               orderby unit.Name
               select new CoordinatedUnit(unit.Id, unit.Name)).ToListAsync(token);
}
