using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>Who watched a video, and which of them liked it: what the rate of its likes is made of.</summary>
public sealed class ListVideoWatchers(LikeReach reach, IVideoLikeLists lists) : IUseCase<VideoWatchersQuery, Page<VideoWatcher>>
{
    public async Task<Result<Page<VideoWatcher>>> HandleAsync(VideoWatchersQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(query.Whose, cancellationToken);
        return scope.IsSuccess
            ? Result<Page<VideoWatcher>>.Success(await lists.WatchersAsync(scope.Value, query.Video, query.List, cancellationToken))
            : scope.Error;
    }
}
