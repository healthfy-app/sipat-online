using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The case is over: the comment goes back to the normal time and is then deleted. Only the operation says it.</summary>
public sealed class ReleaseComment(CommentAccess access, CommentChanges changes) : IUseCase<ReleaseCommentCommand, Done>
{
    public Task<Result<Done>> HandleAsync(ReleaseCommentCommand command, CancellationToken cancellationToken) =>
        changes.HoldingAsync(command.CommentId, token => ReleaseAsync(command.CommentId, token), cancellationToken);

    private async Task<Result<ChangeTrace>> ReleaseAsync(long commentId, CancellationToken cancellationToken)
    {
        var found = await access.ModeratedAsync(commentId, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var (viewer, comment) = found.Value;
        if (!viewer.Operation) return CommentErrors.OperationReleases;
        comment.Released();
        return await changes.KeepAsync(comment, CommentAuditActions.Released, cancellationToken);
    }
}
