using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The moderation looked at what was reported and left the comment: it is back in sight, and the reports are over.</summary>
public sealed class KeepComment(CommentAccess access, CommentChanges changes, ICommentReports reports, TimeProvider clock) : IUseCase<KeepCommentCommand, Done>
{
    public Task<Result<Done>> HandleAsync(KeepCommentCommand command, CancellationToken cancellationToken) =>
        changes.HoldingAsync(command.CommentId, token => KeepAsync(command.CommentId, token), cancellationToken);

    private async Task<Result<ChangeTrace>> KeepAsync(long commentId, CancellationToken cancellationToken)
    {
        var found = await access.ModeratedAsync(commentId, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var (viewer, comment) = found.Value;
        if (comment.AuthorId == viewer.User) return CommentErrors.OwnKeep;
        await reports.SettleAllAsync(comment.Id, viewer.User, clock.GetUtcNow(), cancellationToken);
        comment.Kept();
        return await changes.KeepAsync(comment, CommentAuditActions.Kept, cancellationToken);
    }
}
