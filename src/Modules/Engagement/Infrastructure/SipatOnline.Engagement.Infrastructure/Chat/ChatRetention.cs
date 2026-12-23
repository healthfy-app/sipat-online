using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>The messages of the chat past their time, with their reports, except what is kept as evidence.</summary>
public sealed class ChatRetention(PlatformDbContext db, ChatOptions options) : IRetention
{
    public string Subject => "chat messages";

    public Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var limit = now - options.Kept;
        return db.ChatMessages.Where(item => item.SentAt < limit && item.PreservedAt == null).ExecuteDeleteAsync(cancellationToken);
    }
}
