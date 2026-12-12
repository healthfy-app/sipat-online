using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Likes the video or takes the like back (and its words with it). Asking the same twice changes nothing.</summary>
public sealed class SaveVideoLike(VideoLikePlace places, IVideoLikeStore likes, TimeProvider clock) : IUseCase<SaveVideoLikeCommand, VideoLike>
{
    public async Task<Result<VideoLike>> HandleAsync(SaveVideoLikeCommand command, CancellationToken cancellationToken)
    {
        var found = await places.FindAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess) return Result<VideoLike>.Failure(found.Error);
        var (viewer, place) = found.Value;
        await likes.SetAsync(viewer, place, command.Liked, clock.GetUtcNow(), cancellationToken);
        return Result<VideoLike>.Success(await likes.StateAsync(viewer, place, cancellationToken));
    }
}
