using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The likes under the videos, with the few words of each one.</summary>
public interface IVideoLikeStore
{
    /// <summary>How many liked the video, and whether the person did, with what they wrote.</summary>
    Task<VideoLike> StateAsync(CommentViewer viewer, CommentPlace place, CancellationToken cancellationToken);

    /// <summary>Likes or takes the like back, with its words. Asking the same twice changes nothing.</summary>
    Task SetAsync(CommentViewer viewer, CommentPlace place, bool liked, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Keeps the words of the person's like. False when there is no like to keep them on.</summary>
    Task<bool> FeedbackAsync(CommentViewer viewer, CommentPlace place, string body, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>The videos of the person's trainings that they liked, by the lesson that shows them.</summary>
    Task<IReadOnlyList<MyVideoReaction>> MineAsync(CommentViewer viewer, CancellationToken cancellationToken);
}
