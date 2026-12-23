using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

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

    /// <summary>
    /// Moves the read mark forward, never back. Two tabs reading the same group for the first time race to put its row:
    /// the second one finds it there and only moves it forward, instead of failing on the key.
    /// </summary>
    public async Task MarkAsync(ChatViewer viewer, ChatPlace place, long lastId, CancellationToken cancellationToken)
    {
        if (await RaiseAsync(viewer, place, lastId, cancellationToken) > 0) return;
        if (await db.ChatReads.AnyAsync(item => item.UserId == viewer.User && item.GroupId == place.Key, cancellationToken)) return;
        var row = new ChatReadEntity { UserId = viewer.User, TenantId = viewer.Tenant, GroupId = place.Key, LastReadId = lastId };
        db.ChatReads.Add(row);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            db.Entry(row).State = EntityState.Detached;
            await RaiseAsync(viewer, place, lastId, cancellationToken);
        }
    }

    private Task<int> RaiseAsync(ChatViewer viewer, ChatPlace place, long lastId, CancellationToken cancellationToken) =>
        db.ChatReads.Where(item => item.UserId == viewer.User && item.GroupId == place.Key && item.LastReadId < lastId)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.LastReadId, lastId), cancellationToken);
}
