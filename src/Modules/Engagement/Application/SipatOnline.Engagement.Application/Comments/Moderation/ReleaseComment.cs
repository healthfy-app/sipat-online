using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The case is over: the comment goes back to the normal time and is then deleted. Only the operation says it.</summary>
public sealed class ReleaseComment(CommentAccess access, ICommentStore comments, CommentAudit audit) : IUseCase<ModerateCommentCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ModerateCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratedAsync(command.CommentId, cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var (viewer, comment) = found.Value;
        if (!viewer.Operation) return Result<bool>.Failure(CommentErrors.OperationReleases);
        comment.Released();
        comments.Put(comment);
        await audit.CommentAsync(viewer, "comment.released", comment.Id, cancellationToken);
        await comments.SaveAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
