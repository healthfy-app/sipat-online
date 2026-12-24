using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The report of the likes kept for a moment: who opens it again, or changes a filter and comes back, does not count every company again.</summary>
public interface IVideoLikeMemory
{
    Task<VideoLikeReport> KeptAsync(CompanyScope scope, VideoLikePeriod period, Func<CancellationToken, Task<VideoLikeReport>> count, CancellationToken cancellationToken);
}
