using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The company (its administrators, or the operation inside it) looking after the comments of its people.</summary>
public interface ICommentModeration
{
    Task<Result<CommentDesk>> ListAsync(string? view, Guid? trainingId, PeopleScope scope, string? search, long? before, CancellationToken token);

    Task<Result<CommentAttention>> AttentionAsync(CancellationToken token);

    Task<Result<ModeratedComment>> ReplyAsync(long commentId, string? text, CancellationToken token);

    Task<Result<bool>> RemoveAsync(long commentId, CancellationToken token);

    Task<Result<bool>> KeepAsync(long commentId, CancellationToken token);

    Task<Result<bool>> ReleaseAsync(long commentId, CancellationToken token);
}
