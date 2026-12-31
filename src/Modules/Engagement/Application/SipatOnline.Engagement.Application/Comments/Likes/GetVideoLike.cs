using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The like under a video: whether the person liked it, and how many of the company did.</summary>
public sealed class GetVideoLike(VideoLikePlace places, IVideoLikeQueries likes) : IUseCase<VideoLikeQuery, VideoLike>
{
    public async Task<Result<VideoLike>> HandleAsync(VideoLikeQuery query, CancellationToken cancellationToken)
    {
        var found = await places.FindAsync(query.TrackId, query.LessonId, cancellationToken);
        return found.IsSuccess
            ? Result<VideoLike>.Success(await likes.StateAsync(found.Value.Viewer, found.Value.Place, cancellationToken))
            : Result<VideoLike>.Failure(found.Error);
    }
}
