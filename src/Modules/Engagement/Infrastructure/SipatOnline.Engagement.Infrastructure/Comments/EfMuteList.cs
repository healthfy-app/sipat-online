using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Comments;

public sealed class EfMuteList(PlatformDbContext db) : IMuteList
{
    public async Task<bool> SetAsync(Guid tenant, Guid user, bool muted, Guid by, string? reason, DateTimeOffset now, CancellationToken cancellationToken) =>
        muted
            ? await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO chat."Mutes" ("TenantId", "UserId", "MutedBy", "MutedAt", "Reason")
                VALUES ({tenant}, {user}, {by}, {now}, {reason})
                ON CONFLICT ("TenantId", "UserId") DO NOTHING
                """, cancellationToken) > 0
            : await db.ChatMutes.Where(item => item.UserId == user).ExecuteDeleteAsync(cancellationToken) > 0;
}
