using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

public sealed class GetVideoLike(VideoLikePlace places, IVideoLikeStore likes) : IUseCase<VideoLikeQuery, VideoLike>
{
    public async Task<Result<VideoLike>> HandleAsync(VideoLikeQuery query, CancellationToken cancellationToken)
    {
        var found = await places.FindAsync(query.TrackId, query.LessonId, cancellationToken);
        return found.IsSuccess
            ? Result<VideoLike>.Success(await likes.StateAsync(found.Value.Viewer, found.Value.Place, cancellationToken))
            : Result<VideoLike>.Failure(found.Error);
    }
}
