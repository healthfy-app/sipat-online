using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>How the likes under the videos are read, by who is at them.</summary>
public interface IVideoLikeQueries
{
    /// <summary>How many liked the video, and whether the person did, with what they wrote.</summary>
    Task<VideoLike> StateAsync(CommentViewer viewer, CommentPlace place, CancellationToken cancellationToken);

    /// <summary>The videos of the person's trainings that they liked, by the lesson that shows them.</summary>
    Task<IReadOnlyList<MyVideoReaction>> MineAsync(CommentViewer viewer, CancellationToken cancellationToken);
}
