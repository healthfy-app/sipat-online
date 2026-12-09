using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The like under a video (there is no dislike), the private word on it, and the marks on a person's list of videos.</summary>
public interface IVideoLikes
{
    Task<Result<VideoLike>> GetAsync(Guid trackId, Guid lessonId, CancellationToken token);

    Task<Result<VideoLike>> SaveAsync(Guid trackId, Guid lessonId, bool liked, CancellationToken token);

    Task<Result<VideoLike>> CommentAsync(Guid trackId, Guid lessonId, string? text, CancellationToken token);

    Task<Result<IReadOnlyList<MyVideoReaction>>> MineAsync(CancellationToken token);
}
