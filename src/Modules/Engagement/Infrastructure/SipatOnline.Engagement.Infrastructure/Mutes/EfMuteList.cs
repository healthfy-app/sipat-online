using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Mutes;
using SipatOnline.Engagement.Domain.Mutes;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Engagement.Infrastructure.Mutes;

public sealed class EfMuteList(PlatformDbContext db) : IMuteList
{
    public Task<bool> ReachesAsync(Guid tenant, CompanyReach reach, Guid person, CancellationToken cancellationToken) =>
        CompanyLevels.MayModerateAsync(db, tenant, reach, person, cancellationToken);

    public async Task<bool> SetAsync(MuteOrder order, DateTimeOffset now, CancellationToken cancellationToken) =>
        order.Muted
            ? await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO chat."Mutes" ("TenantId", "UserId", "MutedBy", "MutedAt", "Reason")
                VALUES ({order.Tenant}, {order.Person}, {order.By}, {now}, {order.Reason})
                ON CONFLICT ("TenantId", "UserId") DO NOTHING
                """, cancellationToken) > 0
            : await db.ChatMutes.Where(item => item.UserId == order.Person).ExecuteDeleteAsync(cancellationToken) > 0;
}
