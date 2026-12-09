using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The comments under a video, as a participant reads and writes them while taking a training.</summary>
public interface ICommentThreads
{
    Task<Result<VideoCommentPage>> ListAsync(Guid trackId, Guid lessonId, long? before, CancellationToken token);

    Task<Result<IReadOnlyList<VideoComment>>> RepliesAsync(long commentId, long? after, CancellationToken token);

    Task<Result<VideoComment>> SendAsync(Guid trackId, Guid lessonId, string? text, long? parentId, CancellationToken token);

    Task<Result<CommentLike>> LikeAsync(long commentId, bool liked, CancellationToken token);

    Task<Result<bool>> RemoveAsync(long commentId, CancellationToken token);

    Task<Result<bool>> ReportAsync(long commentId, string? about, CancellationToken token);
}
