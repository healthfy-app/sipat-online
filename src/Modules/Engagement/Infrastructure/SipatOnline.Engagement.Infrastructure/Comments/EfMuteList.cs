using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

namespace SipatOnline.Engagement.Infrastructure.Comments;

public sealed class EfMuteList(PlatformDbContext db) : IMuteList
{
    public async Task<bool> SetAsync(Guid tenant, Guid user, bool muted, Guid by, string? reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var row = await db.ChatMutes.SingleOrDefaultAsync(item => item.UserId == user, cancellationToken);
        if (muted == (row is not null)) return false;
        if (muted) db.ChatMutes.Add(new ChatMuteEntity { TenantId = tenant, UserId = user, MutedBy = by, MutedAt = now, Reason = reason });
        else db.ChatMutes.Remove(row!);
        return true;
    }
}
