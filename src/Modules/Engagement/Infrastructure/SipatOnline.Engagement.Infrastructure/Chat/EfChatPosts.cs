using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The messages in the database, of the company of the address only (the global filter).</summary>
public sealed class EfChatPosts(PlatformDbContext db, ChatModeration moderation) : IChatPosts
{
    private readonly Dictionary<long, ChatMessageEntity> rows = [];

    public async Task<ChatPost?> FindAsync(long id, CancellationToken cancellationToken)
    {
        var row = await db.ChatMessages.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (row is null) return null;
        rows[row.Id] = row;
        return ChatPostRows.ToDomain(row);
    }

    public Task<bool> ModeratedAsync(ChatViewer viewer, long id, CancellationToken cancellationToken) =>
        moderation.Of(viewer, db.ChatMessages.AsNoTracking()).AnyAsync(item => item.Id == id, cancellationToken);

    public async Task AddAsync(ChatPost post, CancellationToken cancellationToken)
    {
        var row = ChatPostRows.NewRow(post);
        db.ChatMessages.Add(row);
        await db.SaveChangesAsync(cancellationToken);
        post.Numbered(row.Id);
        rows[row.Id] = row;
    }

    public void Put(ChatPost post) => ChatPostRows.CopyTo(post, rows[post.Id]);

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
