using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Threads;

/// <summary>Likes a comment (or an answer) or takes the like back. Asking the same twice changes nothing.</summary>
public sealed class LikeComment(CommentAccess access, ICommentLikes likes, TimeProvider clock) : IUseCase<LikeCommentCommand, CommentLike>
{
    public async Task<Result<CommentLike>> HandleAsync(LikeCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ReachedOpenAsync(command.CommentId, cancellationToken);
        if (!found.IsSuccess) return Result<CommentLike>.Failure(found.Error);
        await likes.SetAsync(command.CommentId, found.Value.Viewer, command.Liked, clock.GetUtcNow(), cancellationToken);
        return Result<CommentLike>.Success(new CommentLike(command.Liked, await likes.CountAsync(command.CommentId, cancellationToken)));
    }
}
