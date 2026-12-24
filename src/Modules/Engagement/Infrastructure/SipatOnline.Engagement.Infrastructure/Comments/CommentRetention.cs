using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The comments past their time, with their answers, except what is kept as evidence. They last as long as the chat's messages.</summary>
public sealed class CommentRetention(PlatformDbContext db, ChatOptions options) : IRetention
{
    public string Subject => "video comments";

    public Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var limit = now - options.Kept;
        return db.DeleteThreadsAsync(db.VideoComments.Where(item => item.SentAt < limit), cancellationToken);
    }
}
