using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Likes the video or takes the like back (and its words with it). Asking the same twice changes nothing.</summary>
public sealed class SaveVideoLike(VideoLikePlace places, IVideoLikeStore likes, IVideoLikeQueries queries, TimeProvider clock) : IUseCase<SaveVideoLikeCommand, VideoLike>
{
    public async Task<Result<VideoLike>> HandleAsync(SaveVideoLikeCommand command, CancellationToken cancellationToken)
    {
        var found = await places.FindOpenAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess) return Result<VideoLike>.Failure(found.Error);
        var (viewer, place) = found.Value;
        await likes.SetAsync(viewer, place, command.Liked, clock.GetUtcNow(), cancellationToken);
        return Result<VideoLike>.Success(await queries.StateAsync(viewer, place, cancellationToken));
    }
}
