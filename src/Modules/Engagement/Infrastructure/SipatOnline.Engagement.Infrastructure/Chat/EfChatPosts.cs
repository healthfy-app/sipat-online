using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The messages in the database, of the company of the address only (the global filter).</summary>
public sealed class EfChatPosts(PlatformDbContext db, ChatModeration moderation) : IChatPosts
{
    // its key stays as it is, so a report of it being written at this moment does not wait
    public async Task<ChatPost?> HoldAsync(long id, CancellationToken cancellationToken) =>
        await db.ChatMessages.FromSqlInterpolated($"""SELECT * FROM chat."Messages" WHERE "Id" = {id} FOR NO KEY UPDATE""")
            .AsNoTracking().SingleOrDefaultAsync(cancellationToken) is { } row ? ChatPostRows.ToDomain(row) : null;

    public Task<bool> ModeratedAsync(ChatViewer viewer, long id, CancellationToken cancellationToken) =>
        moderation.Of(viewer, db.ChatMessages.AsNoTracking()).AnyAsync(item => item.Id == id, cancellationToken);

    /// <summary>
    /// One statement and one trip for each message sent: the message, and the read mark of who wrote it. Another tab of
    /// theirs may have read further, or put the mark first: it is found there, and only moves forward.
    /// </summary>
    public async Task AddAsync(ChatPost post, ChatPlace place, CancellationToken cancellationToken)
    {
        var numbers = await db.Database.SqlQuery<long>($"""
            WITH sent AS (
                INSERT INTO chat."Messages" ("TenantId", "UnitId", "AuthorId", "FromOperation", "Body", "SentAt")
                VALUES ({post.TenantId}, {post.UnitId}, {post.AuthorId}, {post.FromOperation}, {post.Body}, {post.SentAt})
                RETURNING "Id"
            ), marked AS (
                INSERT INTO chat."Reads" AS mark ("UserId", "TenantId", "GroupId", "LastReadId")
                SELECT {post.AuthorId}, {post.TenantId}, {place.Key}, sent."Id" FROM sent
                ON CONFLICT ("UserId", "TenantId", "GroupId") DO UPDATE SET "LastReadId" = EXCLUDED."LastReadId"
                WHERE mark."LastReadId" < EXCLUDED."LastReadId"
            )
            SELECT "Id" AS "Value" FROM sent
            """).ToListAsync(cancellationToken);
        post.Numbered(numbers.Single());
    }

    public Task UpdateAsync(ChatPost post, CancellationToken cancellationToken) =>
        db.ChatMessages.Where(item => item.Id == post.Id).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.RemovedAt, post.RemovedAt)
            .SetProperty(item => item.RemovedBy, post.RemovedBy)
            .SetProperty(item => item.RemovalReason, post.RemovalReason)
            .SetProperty(item => item.HiddenAt, post.HiddenAt)
            .SetProperty(item => item.PreservedAt, post.PreservedAt)
            .SetProperty(item => item.PreservedReason, post.PreservedReason), cancellationToken);
}
