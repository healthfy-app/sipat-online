using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>
/// Takes a comment out of sight: the author's own, or anyone's for who moderates. Its answers go with it. What was
/// reported is over when the moderation removes it, never when the author takes their own words back.
/// </summary>
public sealed class CommentRemoval(ICommentStore comments, ICommentReports reports, ICommentTotals totals, CommentAudit audit, TimeProvider clock)
{
    /// <param name="moderated">The moderation found it within its reach: it is theirs to take out of sight.</param>
    public async Task<Result<bool>> RemoveAsync(CommentViewer viewer, CommentEntry comment, bool moderated, CancellationToken cancellationToken)
    {
        var own = comment.AuthorId == viewer.User;
        if (!moderated && !viewer.Moderates && !own) return Result<bool>.Failure(CommentErrors.AuthorOrModeration);
        var now = clock.GetUtcNow();
        if (!comment.Remove(viewer.User, now)) return Result<bool>.Success(true);
        comments.Put(comment);
        if (!own) await reports.ResolveAsync(comment.Id, viewer.User, now, cancellationToken);
        await audit.CommentAsync(viewer, own ? "comment.removed_by_author" : "comment.removed", comment.Id, cancellationToken);
        await comments.SaveAsync(cancellationToken);
        totals.Forget(comment);
        return Result<bool>.Success(true);
    }
}
