using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>Keeps a comment. The same words sent again a moment later give the comment that is already there.</summary>
public sealed class CommentPosting(ICommentStore comments, ICommentTotals totals, CommentOptions options, TimeProvider clock)
{
    /// <param name="answers">It is the moderation answering, which speaks as the company.</param>
    public async Task<CommentEntry> PostAsync(CommentViewer viewer, CommentPlace place, long? parentId, string body, bool answers, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var voice = new CommentVoice(viewer.Tenant, viewer.User, viewer.Operation, FromCompany: (viewer.Moderates || answers) && !viewer.Operation);
        var draft = CommentEntry.Write(voice, place, parentId, body, now);
        if (await comments.RepeatedAsync(draft, now - options.SameComment, cancellationToken) is { } same) return same;
        await comments.AddAsync(draft, cancellationToken);
        totals.Forget(draft);
        return draft;
    }
}
