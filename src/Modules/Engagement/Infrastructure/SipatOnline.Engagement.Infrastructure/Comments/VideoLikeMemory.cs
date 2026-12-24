using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The report of the likes in the memory of this server, one for each set of companies and each period.</summary>
public sealed class VideoLikeMemory(IMemoryCache cache, CommentOptions options) : IVideoLikeMemory
{
    public Task<VideoLikeReport> KeptAsync(CompanyScope scope, VideoLikePeriod period, Func<CancellationToken, Task<VideoLikeReport>> count, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync($"video-like-report:{scope.Key}:{period.Days}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = options.LikeReportKept;
            return count(cancellationToken);
        })!;
}
