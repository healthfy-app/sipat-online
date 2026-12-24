using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// One row for each person (and, for the read mark, for each group). Two taps or two tabs race to put it: the second one
/// finds it there and only brings it forward, instead of failing on the key.
/// </summary>
public sealed class EfChatPresence(PlatformDbContext db) : IChatPresence
{
    public Task<bool> AcceptedAsync(Guid user, CancellationToken cancellationToken) =>
        db.ChatAcceptances.AsNoTracking().AnyAsync(item => item.UserId == user && item.Version >= ChatLimits.NoticeVersion, cancellationToken);

    public async Task<bool> AcceptAsync(ChatViewer viewer, DateTimeOffset now, CancellationToken cancellationToken) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO chat."Acceptances" AS known ("UserId", "TenantId", "Version", "AcceptedAt")
            VALUES ({viewer.User}, {viewer.Tenant}, {ChatLimits.NoticeVersion}, {now})
            ON CONFLICT ("UserId") DO UPDATE SET "Version" = EXCLUDED."Version", "AcceptedAt" = EXCLUDED."AcceptedAt"
            WHERE known."Version" < EXCLUDED."Version"
            """, cancellationToken) > 0;

    public Task<bool> MutedAsync(Guid user, CancellationToken cancellationToken) =>
        db.ChatMutes.AsNoTracking().AnyAsync(item => item.UserId == user, cancellationToken);

    public Task MarkAsync(ChatViewer viewer, ChatPlace place, long lastId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO chat."Reads" AS mark ("UserId", "TenantId", "GroupId", "LastReadId")
            VALUES ({viewer.User}, {viewer.Tenant}, {place.Key}, {lastId})
            ON CONFLICT ("UserId", "TenantId", "GroupId") DO UPDATE SET "LastReadId" = EXCLUDED."LastReadId"
            WHERE mark."LastReadId" < EXCLUDED."LastReadId"
            """, cancellationToken);
}
