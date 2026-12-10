using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The moderation looked at what was reported and left the comment: it is back in sight, and the reports are over.</summary>
public sealed class KeepComment(CommentAccess access, ICommentStore comments, ICommentReports reports, ICommentTotals totals, CommentAudit audit, TimeProvider clock)
    : IUseCase<ModerateCommentCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ModerateCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratedAsync(command.CommentId, cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var (viewer, comment) = found.Value;
        if (comment.AuthorId == viewer.User) return Result<bool>.Failure(CommentErrors.OwnKeep);
        await reports.ResolveAsync(comment.Id, viewer.User, clock.GetUtcNow(), cancellationToken);
        comment.Kept();
        comments.Put(comment);
        await audit.CommentAsync(viewer, "comment.kept", comment.Id, cancellationToken);
        await comments.SaveAsync(cancellationToken);
        totals.Forget(comment);
        return Result<bool>.Success(true);
    }
}
