using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>
/// Takes a comment out of sight: the author's own, or anyone's for who moderates. Its answers go with it. What was
/// reported is over when the moderation removes it, never when the author takes their own words back.
/// </summary>
public sealed class CommentRemoval(CommentChanges changes, ICommentReports reports, TimeProvider clock)
{
    /// <summary>Inside <see cref="CommentChanges.HoldingAsync"/>, with the comment found there.</summary>
    /// <param name="moderated">The moderation found it within its reach: it is theirs to take out of sight.</param>
    public async Task<Result<ChangeTrace>> RemoveAsync(CommentViewer viewer, CommentEntry comment, bool moderated, CancellationToken cancellationToken)
    {
        var own = comment.AuthorId == viewer.User;
        if (!moderated && !viewer.Moderates && !own) return CommentErrors.AuthorOrModeration;
        var now = clock.GetUtcNow();
        if (!comment.Remove(viewer.User, now)) return ChangeTrace.None;
        if (!own) await reports.SettleAllAsync(comment.Id, viewer.User, now, cancellationToken);
        return await changes.KeepAsync(comment, own ? CommentAuditActions.RemovedByAuthor : CommentAuditActions.Removed, cancellationToken);
    }
}
