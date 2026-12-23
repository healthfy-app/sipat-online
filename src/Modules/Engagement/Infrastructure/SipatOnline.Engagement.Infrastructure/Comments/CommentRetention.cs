using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>How long a comment is kept: the same time as the chat's messages.</summary>
public static class CommentRetention
{
    /// <summary>The comments past their time, with their answers, except where one of them is kept as evidence.</summary>
    public static Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var limit = now - ChatStorage.Kept;
        return db.DeleteThreadsAsync(db.VideoComments.Where(item => item.SentAt < limit), token);
    }
}
