using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>
/// The few words of a like: why the person liked the video. Only who liked it writes them, and they do not join the
/// comments under the video: they are read, with the person's name, by who administers the company and by the operation.
/// </summary>
public sealed class SaveLikeFeedback(VideoLikePlace places, IVideoLikeStore likes, IVideoLikeQueries queries, TimeProvider clock) : IUseCase<LikeFeedbackCommand, VideoLike>
{
    public async Task<Result<VideoLike>> HandleAsync(LikeFeedbackCommand command, CancellationToken cancellationToken)
    {
        var found = await places.FindOpenAsync(command.TrackId, command.LessonId, cancellationToken);
        if (!found.IsSuccess) return Result<VideoLike>.Failure(found.Error);
        var (viewer, place) = found.Value;
        var body = CommentWords.Of(command.Text, CommentErrors.EmptyFeedback);
        if (!body.IsSuccess) return Result<VideoLike>.Failure(body.Error);
        if (CommentWords.Refusal(body.Value, CommentErrors.UnsafeFeedback) is { } refusal) return Result<VideoLike>.Failure(refusal);
        if (!await likes.FeedbackAsync(viewer, place, body.Value, clock.GetUtcNow(), cancellationToken)) return Result<VideoLike>.Failure(CommentErrors.LikeFirst);
        return Result<VideoLike>.Success(await queries.StateAsync(viewer, place, cancellationToken));
    }
}
