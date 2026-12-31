using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Observation;

/// <summary>How many of the company liked a video, for the operation to look at: it is never one of them.</summary>
public sealed class GetObservedLike(ObservedVideos videos, IVideoLikeQueries likes) : IUseCase<ObservedLikeQuery, VideoLike>
{
    public async Task<Result<VideoLike>> HandleAsync(ObservedLikeQuery query, CancellationToken cancellationToken)
    {
        var found = await videos.FindAsync(query.TrackId, query.LessonId, cancellationToken);
        return found.IsSuccess
            ? Result<VideoLike>.Success(await likes.StateAsync(found.Value.Observer, found.Value.Place, cancellationToken))
            : Result<VideoLike>.Failure(found.Error);
    }
}
