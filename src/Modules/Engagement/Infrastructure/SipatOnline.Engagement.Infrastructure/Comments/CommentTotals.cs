using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>
/// How many comments a video has. Everyone opens the same video in the same week, so a number that had to be counted
/// is kept for a few seconds, and forgotten the moment one is written, taken away or brought back.
/// </summary>
public sealed class CommentTotals(IMemoryCache cache, CommentOptions options, AfterCommit afterCommit) : ICommentTotals
{
    public async Task<int> CountAsync(Guid tenant, CommentPlace place, IQueryable<VideoCommentEntity> comments, CancellationToken cancellationToken)
    {
        var key = Key(tenant, place.Training, place.Video);
        if (cache.TryGetValue(key, out int kept)) return kept;
        var total = await comments.CountAsync(cancellationToken);
        cache.Set(key, total, options.TotalKept);
        return total;
    }

    public void Forget(CommentEntry entry)
    {
        if (entry.ParentId is null) afterCommit.Run(() => cache.Remove(Key(entry.TenantId, entry.TrainingId, entry.Video)));
    }

    private static string Key(Guid tenant, Guid training, string video) => $"video-comments:{tenant:N}:{training:N}:{video}";
}
