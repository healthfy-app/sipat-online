using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class EfChatPresence(PlatformDbContext db) : IChatPresence
{
    public Task<bool> AcceptedAsync(Guid user, CancellationToken cancellationToken) =>
        db.ChatAcceptances.AsNoTracking().AnyAsync(item => item.UserId == user && item.Version >= ChatLimits.NoticeVersion, cancellationToken);

    public async Task<bool> AcceptAsync(ChatViewer viewer, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var row = await db.ChatAcceptances.SingleOrDefaultAsync(item => item.UserId == viewer.User, cancellationToken);
        if (row is null) db.ChatAcceptances.Add(row = new ChatAcceptanceEntity { UserId = viewer.User, TenantId = viewer.Tenant });
        if (row.Version >= ChatLimits.NoticeVersion) return false;
        row.Version = ChatLimits.NoticeVersion;
        row.AcceptedAt = now;
        return true;
    }

    public Task<bool> MutedAsync(Guid user, CancellationToken cancellationToken) =>
        db.ChatMutes.AsNoTracking().AnyAsync(item => item.UserId == user, cancellationToken);

    public async Task MarkAsync(ChatViewer viewer, ChatPlace place, long lastId, CancellationToken cancellationToken)
    {
        var row = await db.ChatReads.SingleOrDefaultAsync(item => item.UserId == viewer.User && item.GroupId == place.Key, cancellationToken);
        if (row is null) db.ChatReads.Add(new ChatReadEntity { UserId = viewer.User, TenantId = viewer.Tenant, GroupId = place.Key, LastReadId = lastId });
        else if (row.LastReadId < lastId) row.LastReadId = lastId;
        else return;
        await db.SaveChangesAsync(cancellationToken);
    }
}
